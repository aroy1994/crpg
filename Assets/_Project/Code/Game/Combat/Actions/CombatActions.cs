using System.Collections.Generic;
using System.Linq;

namespace Crpg.Game.Combat.Actions
{
    /// <summary>The actions a combatant has available, built from its gear and feats.</summary>
    public static class CombatActions
    {
        public static readonly StrideAction Stride = new StrideAction();
        public static readonly StepAction Step = new StepAction();
        public static readonly RaiseShieldAction RaiseShield = new RaiseShieldAction();
        public static readonly DemoralizeAction Demoralize = new DemoralizeAction();
        public static readonly BattleMedicineAction BattleMedicine = new BattleMedicineAction();
        public static readonly FeintAction Feint = new FeintAction();
        public static readonly FeintAction OverextendingFeint = new FeintAction(overextending: true);
        public static readonly SuddenChargeAction SuddenCharge = new SuddenChargeAction();
        public static readonly DuelingParryAction DuelingParry = new DuelingParryAction();
        public static readonly PointBlankStanceAction PointBlankStance = new PointBlankStanceAction();
        public static readonly DualStrikeAction DoubleSlice = new DualStrikeAction(twinFeint: false);
        public static readonly CommandCompanionAction CommandCompanion = new CommandCompanionAction();
        public static readonly RangerHuntPreyAction HuntPreyAct = new RangerHuntPreyAction();
        public static readonly DualStrikeAction TwinFeint = new DualStrikeAction(twinFeint: true);
        public static readonly TakeCoverAction TakeCover = new TakeCoverAction();
        public static readonly AdministerFirstAidAction FirstAid = new AdministerFirstAidAction();
        public static readonly GrappleAction Grapple = new GrappleAction();
        public static readonly TripAction Trip = new TripAction();
        public static readonly ShoveAction Shove = new ShoveAction();
        public static readonly EscapeAction Escape = new EscapeAction();
        public static readonly StandAction Stand = new StandAction();
        public static readonly CrawlAction Crawl = new CrawlAction();
        public static readonly FollowShoveAction FollowShove = new FollowShoveAction();
        public static readonly SlipAwayAction SlipAway = new SlipAwayAction();
        public static readonly GrantedStrideAction GrantedStride = new GrantedStrideAction();
        public static readonly HideAction Hide = new HideAction();
        public static readonly SneakAction Sneak = new SneakAction();
        public static readonly SeekAction Seek = new SeekAction();
        public static readonly RecallKnowledgeAction RecallKnowledge = new RecallKnowledgeAction();
        public static readonly AidAction Aid = new AidAction();

        public static IReadOnlyList<StrikeAction> StrikesFor(Combatant combatant)
        {
            return combatant.Weapons.Select(w => new StrikeAction(w)).ToList();
        }

        /// <summary>Actions granted by feats (each needs its feat; Strike variants use the main melee weapon).</summary>
        private static IEnumerable<ICombatAction> FeatActionsFor(Combatant combatant)
        {
            bool Has(string featId) => combatant.Feats.Contains(featId);
            var melee = combatant.MeleeWeapon;
            if (melee != null)
            {
                if (Has(ViciousSwingAction.FeatId)) yield return new ViciousSwingAction(melee);
                if (Has(SuddenChargeAction.FeatId)) yield return SuddenCharge;
                if (Has(IntimidatingStrikeAction.FeatId)) yield return new IntimidatingStrikeAction(melee);
                if (Has(LungeAction.FeatId)) yield return new LungeAction(melee);
                if (Has(SnaggingStrikeAction.FeatId)) yield return new SnaggingStrikeAction(melee);
                if (Has(CombatAssessmentAction.FeatId)) yield return new CombatAssessmentAction(melee);
            }

            if (Has(ExactingStrikeAction.FeatId))
            {
                foreach (var weapon in new[] { melee, combatant.RangedWeapon }.Where(w => w != null))
                {
                    yield return new ExactingStrikeAction(weapon);
                }
            }

            // BB-7: Strikes whose rules are in the feat's data (Combat Grab, Brutish Shove).
            foreach (var feat in combatant.StrikeFeats)
            {
                foreach (var weapon in combatant.Weapons.Where(w => FeatDataStrikeAction.Fits(feat, w, combatant)))
                {
                    yield return new FeatDataStrikeAction(weapon, feat);
                }
            }

            // HH-1: actions whose rules are data (stances, rage-like states, one-turn boosts).
            if (combatant.CompanionTypeId != null)
            {
                yield return CommandCompanion;
            }

            if (combatant.Features.Contains(HuntPrey.FeatureId))
            {
                yield return HuntPreyAct;
            }

            // HH-4: the Player Core 2 classes' level-1 moves.
            if (combatant.Features.Contains(ClassMoves.FlurryOfBlows))
            {
                yield return new FlurryOfBlowsAction();
            }

            if (combatant.Features.Contains(ClassMoves.ConfidentFinisher))
            {
                foreach (var weapon in combatant.HeldWeapons.Where(ClassMoves.PreciseWeapon))
                {
                    yield return new ConfidentFinisherAction(weapon);
                }
            }

            if (combatant.Features.Contains(ClassMoves.DeviseAStratagem))
            {
                yield return new DeviseAStratagemAction();
            }

            if (combatant.Features.Contains(ClassMoves.QuickAlchemy) && ResourcePoolsMax(combatant) > 0)
            {
                var types = combatant.SubclassIds.Contains(ClassMoves.Bomber)
                    ? new[] { Rules.Damage.DamageTypes.Acid, Rules.Damage.DamageTypes.Cold, Rules.Damage.DamageTypes.Electricity, Rules.Damage.DamageTypes.Fire }
                    : new[] { Rules.Damage.DamageTypes.Acid };
                foreach (var type in types)
                {
                    yield return new VialBombAction(VialBombAction.Vial(type), combatant);
                }
            }

            // HH-5: the newer classes' level-1 moves.
            if (combatant.Features.Contains(ClassMovesHH5.ChannelElements))
            {
                yield return new ChannelElementsAction();
            }

            if (combatant.Features.Contains(ClassMovesHH5.ElementalBlast))
            {
                foreach (var element in ClassMovesHH5.Elements(combatant))
                {
                    yield return new ElementalBlastAction(element, combatant.Creature.Level, false);
                    yield return new ElementalBlastAction(element, combatant.Creature.Level, true);
                }
            }

            if (combatant.Features.Contains(ClassMovesHH5.ExploitVulnerability))
            {
                yield return new ExploitVulnerabilityAction();
            }

            if (combatant.Features.Contains(ClassMovesHH5.Taunt))
            {
                yield return new TauntAction();
            }

            if (combatant.Features.Contains(ClassMovesHH5.ShiftImmanence))
            {
                yield return new ShiftImmanenceAction();
            }

            if (combatant.Features.Contains(ClassMovesHH5.Overdrive))
            {
                yield return new OverdriveAction();
            }

            if (combatant.Features.Contains(ClassMovesHH5.Tactics))
            {
                yield return new StrikeHardAction();
            }

            foreach (var action in combatant.StateActions)
            {
                yield return action;
            }

            if (Has(DualStrikeAction.DoubleSliceFeatId)) yield return DoubleSlice;
            if (Has(DualStrikeAction.TwinFeintFeatId)) yield return TwinFeint;
            if (Has(DuelingParryAction.FeatId)) yield return DuelingParry;
            if (Has(StrikeAction.PointBlankStanceFeatId) && combatant.RangedWeapon != null) yield return PointBlankStance;
        }

        /// <summary>Everything to show on the action bar, in a sensible order.</summary>
        public static IReadOnlyList<ICombatAction> For(Combatant combatant)
        {
            var actions = new List<ICombatAction>();

            // A free Stride on offer comes first: it's lost as soon as anything else is done.
            if (combatant.PendingStride != null)
            {
                var stride = combatant.PendingStride;
                actions.Add(stride.Destination.HasValue ? FollowShove : stride.MaxFeet > StepAction.StepFeet ? GrantedStride : (ICombatAction)SlipAway);
            }

            // Getting up or getting loose come next while they matter.
            if (combatant.Creature.Conditions.Has(Rules.Conditions.ConditionCatalog.Prone))
            {
                actions.Add(Stand);
                actions.Add(Crawl);
            }

            if (Grapples.Holds(combatant).Any())
            {
                actions.Add(Escape);
            }

            actions.Add(Stride);
            actions.Add(Step);
            actions.Add(Hide);
            actions.Add(Sneak);
            actions.Add(Seek);
            actions.AddRange(StrikesFor(combatant));
            actions.AddRange(FeatActionsFor(combatant));

            if (combatant.ShieldBonus > 0)
            {
                actions.Add(RaiseShield);
            }

            actions.AddRange(Spells.SustainSpellAction.For(combatant));
            actions.Add(TakeCover);
            actions.Add(Demoralize);
            actions.Add(RecallKnowledge);
            actions.Add(Feint);
            actions.Add(Grapple);
            actions.Add(Trip);
            actions.Add(Shove);
            actions.Add(Aid);
            if (combatant.Feats.Contains(FeintAction.OverextendingFeintFeatId))
            {
                actions.Add(OverextendingFeint);
            }
            if (combatant.HasHealersToolkit)
            {
                actions.Add(FirstAid);
                if (combatant.Feats.Contains(Healing.Medicine.BattleMedicineFeatId))
                {
                    actions.Add(BattleMedicine);
                }
            }

            foreach (var item in combatant.Pack.Items.Where(i => !string.IsNullOrEmpty(i.Healing) || i.Elixir != null))
            {
                actions.Add(new UseHealingItemAction(item));
            }

            foreach (var item in combatant.Pack.Items.Where(ApplyPoisonAction.IsInjuryPoison))
            {
                actions.Add(new ApplyPoisonAction(item));
            }

            foreach (var item in combatant.Pack.Items.Where(UseConsumableAction.Handles))
            {
                actions.Add(new UseConsumableAction(item));
            }

            foreach (var item in combatant.Pack.Items.Where(i => i.Bomb != null))
            {
                actions.Add(new BombStrikeAction(item, combatant));
            }

            return actions;
        }

        private static int ResourcePoolsMax(Combatant combatant) => Reactions.ResourcePools.Max(combatant, ClassMoves.VersatileVials);
    }
}
