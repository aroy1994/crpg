using Yarn.Unity;

namespace Crpg.Unity.Dialogue
{
    /// <summary>
    /// PT-2 (item 7): a presenter that shows nothing: on each line it tells <see cref="ConversationFacing"/> who is
    /// speaking, so the speaker and the listeners turn to each other. It finishes at once (the panel paces the line).
    /// </summary>
    public sealed class FacingPresenter : DialoguePresenterBase
    {
        /// <summary>Off while a dream plays (nobody stands there to turn).</summary>
        public System.Func<bool> Quiet { get; set; }

        public override YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
        {
            if (Quiet == null || !Quiet())
            {
                ConversationFacing.Line(line.CharacterName);
            }

            return YarnTask.CompletedTask;
        }
    }
}
