using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace Crpg.Unity.Combat
{
    /// <summary>
    /// Runs one engine step (an action, the end of a turn) so it can stop part-way and ask the player something, such as
    /// "spend a hero point to reroll?", which the rules need answered before the action goes on.
    ///
    /// Why a thread: the rules engine resolves an action in one call, and the question comes deep inside it. The step
    /// runs on a worker thread while the main thread waits for it, so only one thread ever runs engine code at a time.
    /// When the engine asks a question, the worker parks and the main thread carries on drawing frames and shows the
    /// prompt; the answer wakes the worker and the main thread waits again until the step finishes (or asks again).
    /// Engine code never touches Unity; anything that must run on the main thread (event handlers) goes through
    /// <see cref="OnMainThread"/>.
    /// </summary>
    public sealed class EngineStepper : IDisposable
    {
        private readonly object _gate = new object();
        private readonly Queue<Action> _mainThreadWork = new Queue<Action>();
        private readonly int _mainThreadId;
        private readonly Thread _worker;

        private Action _job;
        private Action _mainThreadCall;
        private bool _mainThreadCallDone;
        private bool _jobQueued;
        private bool _jobDone = true;
        private Exception _error;
        private bool _answer;
        private bool _answered;
        private bool _disposed;

        public EngineStepper()
        {
            _mainThreadId = Thread.CurrentThread.ManagedThreadId;
            _worker = new Thread(WorkerLoop) { IsBackground = true, Name = "CRPG engine step" };
            _worker.Start();
        }

        /// <summary>The question the paused step is waiting on, or null.</summary>
        public object Pending { get; private set; }

        /// <summary>A step is under way (running, or paused on a question).</summary>
        public bool InStep => !_jobDone;

        private bool OnMain => Thread.CurrentThread.ManagedThreadId == _mainThreadId;

        /// <summary>Runs the step. True if it finished; false if it's paused on <see cref="Pending"/>.</summary>
        public bool Run(Action job)
        {
            if (!OnMain)
            {
                throw new InvalidOperationException("Engine steps start on the main thread.");
            }

            if (InStep)
            {
                throw new InvalidOperationException("A step is already under way.");
            }

            lock (_gate)
            {
                _job = job;
                _jobQueued = true;
                _jobDone = false;
                Monitor.PulseAll(_gate);
            }

            return WaitForWorker();
        }

        /// <summary>Answers the pending question and lets the step go on. True if the step then finished.</summary>
        public bool Answer(bool yes)
        {
            lock (_gate)
            {
                if (Pending == null)
                {
                    return !InStep;
                }

                Pending = null;
                _answer = yes;
                _answered = true;
                Monitor.PulseAll(_gate);
            }

            return WaitForWorker();
        }

        /// <summary>
        /// Called by engine-side code on the worker: shows the question and waits for the answer. On the main thread (a
        /// step that isn't running through this stepper) there's nobody to wait for, so the answer is "no".
        /// </summary>
        public bool Ask(object question)
        {
            if (OnMain || _disposed)
            {
                return false;
            }

            lock (_gate)
            {
                _answered = false;
                Pending = question;
                Monitor.PulseAll(_gate);
                while (!_answered && !_disposed)
                {
                    Monitor.Wait(_gate);
                }

                return _answer && !_disposed;
            }
        }

        /// <summary>Runs the action now if on the main thread, otherwise once the step hands control back.</summary>
        public void OnMainThread(Action action)
        {
            if (OnMain)
            {
                action();
                return;
            }

            lock (_gate)
            {
                _mainThreadWork.Enqueue(action);
            }
        }

        /// <summary>
        /// Runs the function on the main thread and returns its result, waiting for it: for engine-side code that has to
        /// ask Unity something (a raycast for line of sight). The main thread is waiting on the step, so it runs the call.
        /// </summary>
        public T OnMainThreadNow<T>(Func<T> call)
        {
            if (OnMain || _disposed)
            {
                return call();
            }

            var result = default(T);
            Exception error = null;
            lock (_gate)
            {
                _mainThreadCall = () =>
                {
                    try
                    {
                        result = call();
                    }
                    catch (Exception e)
                    {
                        error = e;
                    }
                };
                _mainThreadCallDone = false;
                Monitor.PulseAll(_gate);
                while (!_mainThreadCallDone && !_disposed)
                {
                    Monitor.Wait(_gate);
                }
            }

            if (error != null)
            {
                ExceptionDispatchInfo.Capture(error).Throw();
            }

            return result;
        }

        /// <summary>Runs the work the step queued for the main thread.</summary>
        public void DrainMainThreadWork()
        {
            while (true)
            {
                Action next;
                lock (_gate)
                {
                    if (_mainThreadWork.Count == 0)
                    {
                        return;
                    }

                    next = _mainThreadWork.Dequeue();
                }

                next();
            }
        }

        /// <summary>Says "no" to every question until the step is over (the fight is being thrown away).</summary>
        public void Abandon()
        {
            while (Pending != null)
            {
                Answer(false);
            }

            lock (_gate)
            {
                _mainThreadWork.Clear();
            }
        }

        public void Dispose()
        {
            lock (_gate)
            {
                _disposed = true;
                _answered = true;
                Pending = null;
                Monitor.PulseAll(_gate);
            }
        }

        private bool WaitForWorker()
        {
            lock (_gate)
            {
                while (!_jobDone && Pending == null)
                {
                    if (_mainThreadCall != null)
                    {
                        // The worker waits for this, so running it while holding the gate can't race the engine.
                        var call = _mainThreadCall;
                        _mainThreadCall = null;
                        call();
                        _mainThreadCallDone = true;
                        Monitor.PulseAll(_gate);
                        continue;
                    }

                    Monitor.Wait(_gate);
                }

                if (!_jobDone)
                {
                    return false;
                }

                var error = _error;
                _error = null;
                _job = null;
                if (error != null)
                {
                    ExceptionDispatchInfo.Capture(error).Throw();
                }

                return true;
            }
        }

        private void WorkerLoop()
        {
            while (true)
            {
                Action job;
                lock (_gate)
                {
                    while (!_jobQueued && !_disposed)
                    {
                        Monitor.Wait(_gate);
                    }

                    if (_disposed)
                    {
                        return;
                    }

                    job = _job;
                    _jobQueued = false;
                }

                Exception error = null;
                try
                {
                    job();
                }
                catch (Exception e)
                {
                    error = e;
                }

                lock (_gate)
                {
                    _error = error;
                    _jobDone = true;
                    Monitor.PulseAll(_gate);
                }
            }
        }
    }
}
