using Crpg.Data;
using UnityEngine.UIElements;

namespace Crpg.UI.Common
{
    /// <summary>
    /// V-3: which painted icon an action, item or condition shows. The code only adds an element with a class
    /// ("action-icon action-icon--strike"); the USS says which picture that class draws, so the skin stays in one place.
    /// </summary>
    public static class UiIcons
    {
        /// <summary>An icon element: <paramref name="kind"/> is "action-icon", "item-icon" or "condition-icon".</summary>
        public static VisualElement Icon(string kind, string key)
        {
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList(kind);
            icon.AddToClassList($"{kind}--{key}");
            return icon;
        }

        /// <summary>An action's icon key from its ID ("action.strike:item.longsword" is a strike).</summary>
        public static string ForAction(string actionId)
        {
            var id = actionId ?? string.Empty;
            var colon = id.IndexOf(':');
            var root = (colon >= 0 ? id.Substring(0, colon) : id).Replace("action.", string.Empty);
            switch (root)
            {
                case "stride":
                case "crawl":
                case "granted-stride":
                case "sudden-charge":
                case "slip-away":
                    return "move";
                case "step":
                    return "step";
                case "raise-a-shield":
                case "dueling-parry":
                case "take-cover":
                    return "shield";
                case "seek":
                case "recall-knowledge":
                case "combat-assessment":
                case "hunt-prey":
                    return "seek";
                case "hide":
                case "sneak":
                    return "hide";
                case "cast":
                case "sustain":
                case "aura":
                    return "spell";
                case "use-item":
                case "bomb":
                case "apply-poison":
                case "battle-medicine":
                case "administer-first-aid":
                    return "item";
                case "grapple":
                case "trip":
                case "shove":
                case "follow-shove":
                case "grab":
                case "escape":
                case "feint":
                case "feint-overextending":
                case "demoralize":
                    return "maneuver";
                case "stand":
                    return "stand";
                default:
                    return root.Contains("strike") || root == "double-slice" || root == "twin-feint" || root == "lunge" || root == "vicious-swing" ? "strike" : "other";
            }
        }

        /// <summary>An item's icon key from its type (and a consumable's kind).</summary>
        public static string ForItem(ItemData item)
        {
            switch (item)
            {
                case WeaponData _:
                    return "weapon";
                case ArmorData _:
                    return "armor";
                case ShieldData _:
                    return "shield";
                case ConsumableData consumable:
                    return consumable.ConsumableType == "ammunition" ? "ammo" : consumable.ConsumableType == "scroll" ? "scroll" : "consumable";
                case RuneData _:
                case MagicItemData _:
                    return "magic";
                default:
                    return item != null && item.Id != null && item.Id.Contains("coin") ? "treasure" : "gear";
            }
        }

        /// <summary>A condition's icon key ("condition.off-guard" is "off-guard"; ones without their own icon share one).</summary>
        public static string ForCondition(string conditionId)
        {
            var key = (conditionId ?? string.Empty).Replace("condition.", string.Empty);
            switch (key)
            {
                case "frightened":
                case "fleeing":
                    return "frightened";
                case "off-guard":
                    return "off-guard";
                case "prone":
                    return "prone";
                case "dying":
                case "doomed":
                    return "dying";
                case "wounded":
                case "drained":
                    return "wounded";
                case "unconscious":
                case "paralyzed":
                    return "unconscious";
                case "sickened":
                    return "sickened";
                case "slowed":
                case "fatigued":
                    return "slowed";
                case "stunned":
                case "stunned-timed":
                case "dazzled":
                    return "stunned";
                case "grabbed":
                case "restrained":
                case "immobilized":
                    return "grabbed";
                case "concealed":
                case "invisible":
                    return "hidden";
                case "persistent-damage":
                    return "burning";
                default:
                    return "other";
            }
        }
    }
}
