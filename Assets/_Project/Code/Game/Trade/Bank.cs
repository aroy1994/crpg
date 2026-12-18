using System;
using Crpg.Data;
using Crpg.Game.Party;

namespace Crpg.Game.Trade
{
    /// <summary>
    /// GG-7: House Fennimore's agent holds coin for a fee and lends small sums on clear terms: a flat charge on top,
    /// due by a set day. A loan not repaid by then costs standing with the bank (once per loan) and stays owed.
    /// </summary>
    public static class Bank
    {
        /// <summary>Puts coin in; the fee comes off what's held. Returns why not, or null.</summary>
        public static string Deposit(PartyState party, int copper, EconomySettingsData settings)
        {
            if (copper <= 0 || !party.Purse.TrySpend(copper))
            {
                return "Not enough coin.";
            }

            party.Trade.Banked += copper - Fee(copper, settings);
            return null;
        }

        public static int Fee(int copper, EconomySettingsData settings) => (int)Math.Ceiling(copper * settings.BankFee);

        /// <summary>Takes coin out (no fee). Returns why not, or null.</summary>
        public static string Withdraw(PartyState party, int copper)
        {
            if (copper <= 0 || copper > party.Trade.Banked)
            {
                return "The bank doesn't hold that much of yours.";
            }

            party.Trade.Banked -= copper;
            party.Purse.Add(copper);
            return null;
        }

        /// <summary>The most the agent lends at the party's level.</summary>
        public static int LoanLimit(int level, EconomySettingsData settings) =>
            settings.LoanLimitByLevel.Count == 0 ? 0 : settings.LoanLimitByLevel[Math.Max(0, Math.Min(settings.LoanLimitByLevel.Count - 1, level))];

        /// <summary>What a loan of this size costs to repay.</summary>
        public static int Repayment(int copper, EconomySettingsData settings) => copper + (int)Math.Ceiling(copper * settings.LoanCharge);

        /// <summary>Borrows; one loan at a time, never after a missed one is still owed. Returns why not, or null.</summary>
        public static string Borrow(PartyState party, int copper, int level, EconomySettingsData settings)
        {
            if (party.Trade.Owed > 0)
            {
                return "One loan at a time. The first is still on the books.";
            }

            if (copper <= 0 || copper > LoanLimit(level, settings))
            {
                return "More than the House will lend you.";
            }

            if (!string.IsNullOrEmpty(settings.BankFaction) && party.Standing.Get(settings.BankFaction) < -20)
            {
                return "The House doesn't lend to you.";
            }

            party.Purse.Add(copper);
            party.Trade.Owed = Repayment(copper, settings);
            party.Trade.DueDay = party.Clock.Day + settings.LoanDays;
            return null;
        }

        /// <summary>Repays what's owed, from the purse and then the bank. Returns why not, or null.</summary>
        public static string Repay(PartyState party)
        {
            var owed = party.Trade.Owed;
            if (owed <= 0)
            {
                return "You owe the House nothing.";
            }

            var fromBank = Math.Max(0, owed - party.Purse.Copper);
            if (fromBank > party.Trade.Banked || !party.Purse.TrySpend(owed - fromBank))
            {
                return "Not enough coin to clear it.";
            }

            party.Trade.Banked -= fromBank;
            party.Trade.Owed = 0;
            party.Trade.DueDay = 0;
            return null;
        }

        /// <summary>Called as days pass: a loan past its day costs standing with the bank, once.</summary>
        public static bool CheckDue(PartyState party, EconomySettingsData settings)
        {
            if (party.Trade.Owed <= 0 || party.Trade.DueDay <= 0 || party.Clock.Day <= party.Trade.DueDay)
            {
                return false;
            }

            party.Trade.Missed++;
            party.Trade.DueDay = 0; // stays owed, but costs standing only once
            if (!string.IsNullOrEmpty(settings.BankFaction))
            {
                party.Standing.Change(settings.BankFaction, -settings.MissedPaymentLoss, "a missed loan payment");
            }

            return true;
        }
    }
}
