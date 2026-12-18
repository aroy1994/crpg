using Crpg.Unity.Session;
using UnityEngine;

namespace Crpg.Unity.World
{
    /// <summary>
    /// FF-4: the blast memorial grows with the story and with what the party gives: the cairn, then the painted board,
    /// then the cut stone (stage 3 only adds a line to the stone). Shows every look up to the current stage.
    /// </summary>
    public sealed class MemorialStages : MonoBehaviour
    {
        [SerializeField] private GameObject[] looks = new GameObject[0];

        private float _next;

        public int Shown { get; private set; } = -1;

        public void Set(GameObject[] stageLooks) => looks = stageLooks;

        private void OnEnable() => Refresh();

        private void Update()
        {
            // The stage moves only after a conversation or a story step: checking twice a second is plenty.
            if (Time.unscaledTime >= _next)
            {
                _next = Time.unscaledTime + 0.5f;
                Refresh();
            }
        }

        public void Refresh()
        {
            var party = GameSession.PartyForScene();
            var stage = party == null ? 0 : Crpg.Game.World.Activities.MemorialStage(party);
            if (stage == Shown)
            {
                return;
            }

            Shown = stage;
            for (var i = 0; i < looks.Length; i++)
            {
                if (looks[i] != null)
                {
                    looks[i].SetActive(i <= stage);
                }
            }
        }
    }
}
