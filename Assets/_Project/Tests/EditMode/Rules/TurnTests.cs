using System;
using Crpg.Rules.Actions;
using NUnit.Framework;

namespace Crpg.Tests.EditMode.Rules
{
    public class TurnTests
    {
        private static TurnState NewTurn()
        {
            var turn = new TurnState();
            turn.StartTurn();
            return turn;
        }

        private static int PenaltyValue(Crpg.Rules.Modifiers.Modifier modifier)
        {
            return modifier?.Value ?? 0;
        }

        [Test]
        public void StartTurn_Gives3ActionsAnd1Reaction()
        {
            var turn = NewTurn();

            Assert.AreEqual(3, turn.ActionsRemaining);
            Assert.AreEqual(1, turn.ReactionsRemaining);
        }

        [Test]
        public void MultipleAttackPenalty_AcrossThreeAttacks()
        {
            var turn = NewTurn();

            Assert.AreEqual(0, PenaltyValue(turn.UseAttack(agile: false)));
            Assert.AreEqual(-5, PenaltyValue(turn.UseAttack(agile: false)));
            Assert.AreEqual(-10, PenaltyValue(turn.UseAttack(agile: false)));
            Assert.AreEqual(0, turn.ActionsRemaining);
        }

        [Test]
        public void MultipleAttackPenalty_AgileIsSmaller()
        {
            var turn = NewTurn();

            Assert.AreEqual(0, PenaltyValue(turn.UseAttack(agile: true)));
            Assert.AreEqual(-4, PenaltyValue(turn.UseAttack(agile: true)));
            Assert.AreEqual(-8, PenaltyValue(turn.UseAttack(agile: true)));
        }

        [TestCase(0, false, 0)]
        [TestCase(1, false, -5)]
        [TestCase(2, false, -10)]
        [TestCase(5, false, -10)]
        [TestCase(1, true, -4)]
        [TestCase(4, true, -8)]
        public void MultipleAttackPenalty_Table(int attacksAlreadyMade, bool agile, int expected)
        {
            Assert.AreEqual(expected, MultipleAttackPenalty.For(attacksAlreadyMade, agile));
        }

        [Test]
        public void MultipleAttackPenalty_UsesTheCurrentWeapon()
        {
            var turn = NewTurn();
            turn.UseAttack(agile: true);

            Assert.AreEqual(-5, PenaltyValue(turn.NextAttackPenalty(agile: false)), "A non-agile second attack takes -5 even after an agile first attack.");
        }

        [Test]
        public void MultipleAttackPenalty_ResetsEachTurn()
        {
            var turn = NewTurn();
            turn.UseAttack(agile: false);
            turn.UseAttack(agile: false);

            turn.StartTurn();

            Assert.AreEqual(0, turn.AttacksThisTurn);
            Assert.IsNull(turn.NextAttackPenalty(agile: false));
        }

        [Test]
        public void TwoActionActivity_Leaves1Action()
        {
            var turn = NewTurn();

            turn.Use(ActionCost.Two);

            Assert.AreEqual(1, turn.ActionsRemaining);
            Assert.IsFalse(turn.CanUse(ActionCost.Two));
            Assert.IsFalse(turn.TryUse(ActionCost.Three));
            Assert.Throws<InvalidOperationException>(() => turn.Use(ActionCost.Two));
            Assert.AreEqual(1, turn.ActionsRemaining, "A failed attempt spends nothing.");
        }

        [Test]
        public void FreeActions_CostNothing()
        {
            var turn = NewTurn();

            turn.Use(ActionCost.Free);
            turn.Use(ActionCost.Free);

            Assert.AreEqual(3, turn.ActionsRemaining);
            Assert.AreEqual(1, turn.ReactionsRemaining);
        }

        [Test]
        public void Reaction_UsedOnce_ThenRefreshesAtTurnStart()
        {
            var turn = NewTurn();

            turn.Use(ActionCost.Reaction);

            Assert.AreEqual(0, turn.ReactionsRemaining);
            Assert.IsFalse(turn.TryUse(ActionCost.Reaction));
            Assert.AreEqual(3, turn.ActionsRemaining, "Reactions don't use actions.");

            turn.StartTurn();

            Assert.AreEqual(1, turn.ReactionsRemaining);
        }

        [Test]
        public void Stride_SpendsAnAction_AndReportsFeet()
        {
            var turn = NewTurn();

            Assert.AreEqual(90, turn.MaxMovementFeet(30));
            Assert.AreEqual(30, turn.Stride(30));
            Assert.AreEqual(2, turn.ActionsRemaining);
            Assert.AreEqual(60, turn.MaxMovementFeet(30));
        }

        [Test]
        public void StartTurn_AppliesLostAndExtraActions_NeverBelowZero()
        {
            var turn = new TurnState();

            turn.StartTurn(actionsLost: 1);
            Assert.AreEqual(2, turn.ActionsRemaining);

            turn.StartTurn(extraActions: 1);
            Assert.AreEqual(4, turn.ActionsRemaining);

            turn.StartTurn(actionsLost: 5);
            Assert.AreEqual(0, turn.ActionsRemaining);
            Assert.AreEqual(3, turn.ActionsLostThisTurn);
        }

        [Test]
        public void ActionCost_OfActions_RejectsOutOfRange()
        {
            Assert.AreEqual(ActionCost.Two, ActionCost.OfActions(2));
            Assert.Throws<ArgumentOutOfRangeException>(() => ActionCost.OfActions(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ActionCost.OfActions(4));
        }
    }
}
