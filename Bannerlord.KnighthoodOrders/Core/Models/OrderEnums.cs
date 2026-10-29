namespace Bannerlord.KnighthoodOrders.Core.Models
{
    public enum TroopTreeType
    {
        Regular,
        Noble
    }

    public enum TroopFormationType
    {
        Infantry,
        Ranged,
        Cavalry,
        HorseArcher
    }

    public enum CultureSourceType
    {
        ClanOrOrder,
        Clan,
        Order,
        Settlement
    }

    public enum OrderRank
    {
        Outsider = 0,      // 0 - 49 Favore: Nessuna truppa reclutabile
        LayBrother = 1,    // 50 - 149 Favore: Recluta Baluardi (max 4 per stagione), 0 Cavalieri
        KnightBrother = 2, // 150 - 299 Favore: Sblocca Cavalieri (max 2 per stagione), max 8 Baluardi
        Commander = 3,     // 300 - 499 Favore: max 5 Cavalieri, max 15 Baluardi per stagione
        Grandmaster = 4    // 500+ Favore: max 10 Cavalieri, max 25 Baluardi per stagione
    }

    public enum OrderQuestType
    {
        None = 0,
        PurgeOutlawHost = 1,      // Caccia alla masnada di disertori (Outsider)
        RivalTrialOfHonor = 2,    // Sfida campale contro la compagnia dell'ordine rivale (Knight Brother)
        TournamentChampion = 3,   // Vincere un torneo a nome dell'ordine in specifica città (Knight Brother)
        DeliverMessage = 4,       // Consegna dispaccio urgente a un altro capitolo o città (Outsider)
        ClearHideout = 5,         // Distruggi un covo di banditi vicino al capitolo (Lay Brother)
        ArmoryDelivery = 6,       // Consegna armi/scudi per rifornire l'armeria del capitolo (Lay Brother)
        HuntOathbreaker = 7,      // Caccia allo spergiuro / cavaliere rinnegato (Knight Brother)
        VillageRelief = 8,        // Ronda e presidio villaggio legato al capitolo (Outsider)
        WarhorseDelivery = 9      // Rifornimento cavalcature di guerra per il capitolo (Lay Brother)
    }

    public enum OrderQuestState
    {
        NotStarted = 0,
        InProgress = 1,
        ReadyToComplete = 2,
        Completed = 3,
        Failed = 4
    }
}
