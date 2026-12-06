using System;
using System.Threading;
using Yarn.Unity;

namespace Crpg.Unity.Dialogue
{
    /// <summary>A presenter that shows nothing: it only tells the controller when a conversation has ended.</summary>
    public sealed class ConversationTracker : DialoguePresenterBase
    {
        public Action Ended { get; set; }

        public override YarnTask OnDialogueCompleteAsync(CancellationToken token)
        {
            Ended?.Invoke();
            return YarnTask.CompletedTask;
        }
    }
}
