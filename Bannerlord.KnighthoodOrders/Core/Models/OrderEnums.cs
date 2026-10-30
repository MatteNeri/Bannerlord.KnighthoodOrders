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
        Outsider = 0,
        Novice = 1,
        LayBrother = 2,
        KnightBrother = 3,
        KnightCommander = 4,
        HighPaladin = 5
    }

    public enum OrderQuestType
    {
        None = 0,
        PurgeOutlawHost = 1,      // Caccia alla masnada di disertori (Esterni & Membri R1+)
        RivalTrialOfHonor = 2,    // Sfida campale contro la compagnia dell'ordine rivale (Membri R3+)
        TournamentChampion = 3,   // Vincere un torneo a nome dell'ordine in specifica città (Membri R2+)
        DeliverMessage = 4,       // Consegna dispaccio urgente a un altro capitolo o città (Esterni)
        ClearHideout = 5,         // Distruggi un covo di banditi vicino al capitolo (Membri R1+)
        ArmoryDelivery = 6,       // Consegna armi/scudi per rifornire l'armeria del capitolo (Esterni)
        HuntOathbreaker = 7,      // Caccia allo spergiuro / cavaliere rinnegato (Membri R2+)
        VillageRelief = 8,        // Ronda e presidio villaggio legato al capitolo (Esterni & Membri R1+)
        WarhorseDelivery = 9,     // Rifornimento cavalcature di guerra per il capitolo (Esterni)
        CommanderTrial = 10,      // Prova di Comando (Rango 3 -> 4) con distaccamento di 12 unità dell'ordine
        HighPaladinTrial = 11     // La Schiera Consacrata (Rango 4 -> 5) contro l'Armata del Gran Campione Rivale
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
