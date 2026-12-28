// Written by tools/units/build.py from the records in units/ of tanged123/maximum-yield. Do not edit: change the record and run it again.
using System;
using System.Collections.Generic;

namespace EqualizerMod
{
    /// <summary>What Equalizer Mod knows about single units. units/README.md says what each field of a record means.</summary>
    internal static class UnitTables
    {
        /// <summary>How freely the AI may fly each aircraft, and the jobs it can stand in for.</summary>
        internal static readonly Dictionary<string, (AiUse Use, AiJob Jobs)> Aircraft = new Dictionary<string, (AiUse Use, AiJob Jobs)>(StringComparer.OrdinalIgnoreCase)
        {
            ["COIN"] = (AiUse.Common, AiJob.Prop),
            ["trainer"] = (AiUse.Common, AiJob.Light),
            ["VTOLTrainer1"] = (AiUse.Common, AiJob.Light),
            ["Aryx_PropAttacker1"] = (AiUse.Common, AiJob.Prop | AiJob.Light),
            ["UCAV1"] = (AiUse.Common, AiJob.Drone),
            ["P_MiniDrone1"] = (AiUse.Common, AiJob.Light | AiJob.Drone),
            ["Aryx_LightFighter1"] = (AiUse.Common, AiJob.Light | AiJob.Fighter),
            ["qs46"] = (AiUse.AceOnly, AiJob.None),
            ["ms17poacher"] = (AiUse.Common, AiJob.Light | AiJob.Drone),
            ["OH58D_Kiowa"] = (AiUse.Common, AiJob.AttackHelo),
            ["AH16N_LittleOwl"] = (AiUse.Common, AiJob.AttackHelo | AiJob.UtilityHelo),
            ["UtilityHelo1"] = (AiUse.Common, AiJob.UtilityHelo),
            ["AttackHelo1"] = (AiUse.Common, AiJob.AttackHelo),
            ["Aryx_LightHelicopter1"] = (AiUse.Common, AiJob.AttackHelo),
            ["AH31_Kukri"] = (AiUse.Common, AiJob.AttackHelo),
            ["BlueThunder"] = (AiUse.Common, AiJob.AttackHelo),
            ["SAH24_WildVepr"] = (AiUse.Common, AiJob.AttackHelo | AiJob.UtilityHelo),
            ["BS_RH68Sparrowhawk"] = (AiUse.Rare, AiJob.AttackHelo),
            ["SAH10A_Adder"] = (AiUse.Common, AiJob.AttackHelo),
            ["SolFaith_TankHelo1"] = (AiUse.Rare, AiJob.AttackHelo | AiJob.UtilityHelo),
            ["Behemoth_BigVepr"] = (AiUse.Rare, AiJob.AttackHelo),
            ["ka50_blackshark"] = (AiUse.AceOnly, AiJob.None),
            ["UT_Angler"] = (AiUse.Rare, AiJob.UtilityHelo | AiJob.SubmarineHunter),
            ["QuadVTOL1"] = (AiUse.Common, AiJob.Transport),
            ["CAS1"] = (AiUse.Common, AiJob.Attack),
            ["A10E_Thunderbolt"] = (AiUse.Common, AiJob.Attack),
            ["Su25_Frogfoot"] = (AiUse.Common, AiJob.Attack),
            ["BS_FS9BLawin"] = (AiUse.Rare, AiJob.Attack),
            ["SuperBuccaneerS1A_Local"] = (AiUse.Common, AiJob.Light | AiJob.Attack),
            ["JF17_Thunder"] = (AiUse.Common, AiJob.Light | AiJob.Fighter),
            ["MiG21K"] = (AiUse.Common, AiJob.Light | AiJob.Fighter),
            ["F4E_Phantom"] = (AiUse.Common, AiJob.Light | AiJob.Fighter),
            ["mig29_Fulcrum"] = (AiUse.Common, AiJob.Fighter),
            ["mig29smt_Fulcrum"] = (AiUse.Common, AiJob.Fighter),
            ["Fighter1"] = (AiUse.Common, AiJob.Fighter),
            ["Aryx_F16M_KingViper"] = (AiUse.Common, AiJob.Fighter),
            ["F16XL"] = (AiUse.Common, AiJob.Fighter),
            ["F15C_Eagle"] = (AiUse.Common, AiJob.Fighter),
            ["F15E_StrikeEagle"] = (AiUse.Common, AiJob.Fighter | AiJob.Attack),
            ["F15EX_MTD"] = (AiUse.Common, AiJob.Fighter),
            ["1509_palafighter1"] = (AiUse.Common, AiJob.Fighter),
            ["RafaleM_AC8"] = (AiUse.Common, AiJob.Fighter),
            ["Su33_FlankerD"] = (AiUse.Common, AiJob.Fighter),
            ["Su35S"] = (AiUse.Common, AiJob.Fighter),
            ["MiG31B"] = (AiUse.Common, AiJob.Fighter),
            ["PALA_KR44_Revenant"] = (AiUse.Common, AiJob.Fighter),
            ["SmallFighter1"] = (AiUse.Common, AiJob.Fighter),
            ["JP_FS20_CTOL"] = (AiUse.Common, AiJob.Fighter),
            ["JP_FS20_E"] = (AiUse.Rare, AiJob.Fighter | AiJob.Attack),
            ["JP_EF20_G"] = (AiUse.Rare, AiJob.Support),
            ["P_Trisurface1"] = (AiUse.Rare, AiJob.Fighter),
            ["JP_FQ20_AN"] = (AiUse.AceOnly, AiJob.None),
            ["kestrel"] = (AiUse.Rare, AiJob.Light | AiJob.Drone),
            ["P220Primrose"] = (AiUse.Rare, AiJob.Support),
            ["Su57_Felon"] = (AiUse.Common, AiJob.Fighter),
            ["Multirole1"] = (AiUse.Common, AiJob.Fighter),
            ["BS_KR37Rosomakha"] = (AiUse.Rare, AiJob.Fighter),
            ["JP_KR67_B"] = (AiUse.Common, AiJob.Fighter),
            ["JP_KRB67_A"] = (AiUse.Common, AiJob.Fighter | AiJob.Attack),
            ["JP_KR67_X2"] = (AiUse.Rare, AiJob.Fighter),
            ["Aryx_F22E_StrikeRaptor"] = (AiUse.Rare, AiJob.Fighter),
            ["AC7_YF23_BlackWidowII"] = (AiUse.Rare, AiJob.Fighter),
            ["F35A_Vector2080"] = (AiUse.Rare, AiJob.Fighter),
            ["J20_NativeMinimum"] = (AiUse.Rare, AiJob.Fighter),
            ["Eroge_J36_Yulong"] = (AiUse.Rare, AiJob.Fighter),
            ["Aryx_Interceptor1"] = (AiUse.Rare, AiJob.Fighter),
            ["ASFX_ShindenII"] = (AiUse.AceOnly, AiJob.Fighter),
            ["Su34_Fullback"] = (AiUse.Common, AiJob.Fighter | AiJob.Attack),
            ["A55BEvictor_Local"] = (AiUse.Rare, AiJob.Attack | AiJob.Bomber),
            ["PB22Trident"] = (AiUse.Rare, AiJob.Bomber),
            ["Darkreach"] = (AiUse.Common, AiJob.Bomber),
            ["FastBomber1"] = (AiUse.Common, AiJob.Bomber),
            ["B1B_Lancer"] = (AiUse.Rare, AiJob.Bomber),
            ["B52J"] = (AiUse.Rare, AiJob.Bomber),
            ["NukeOps_Huntsmen"] = (AiUse.Rare, AiJob.Fighter),
            ["baanish_centurion"] = (AiUse.Rare, AiJob.Bomber),
            ["baanish_praetor"] = (AiUse.AceOnly, AiJob.Bomber),
            ["UT_Skua"] = (AiUse.Rare, AiJob.Support | AiJob.SubmarineHunter),
            ["P5_Mako"] = (AiUse.Common, AiJob.Bomber),
            ["EW1"] = (AiUse.Common, AiJob.Support),
            ["EA36_AC8"] = (AiUse.Rare, AiJob.Support),
            ["E9_Blackout"] = (AiUse.Rare, AiJob.Support),
            ["YAL1"] = (AiUse.AceOnly, AiJob.Support),
            ["BS_UC48Bustard"] = (AiUse.Rare, AiJob.Transport),
            ["JP_KC75"] = (AiUse.Rare, AiJob.Transport),
            ["CargoJet1"] = (AiUse.Common, AiJob.Transport),
            ["Aryx_CargoPlane1"] = (AiUse.Rare, AiJob.Transport),
            ["JP_AC75"] = (AiUse.Rare, AiJob.Attack),
            ["C31F_Transport"] = (AiUse.AceOnly, AiJob.Transport),
            ["HeavyLiftTandem1"] = (AiUse.Rare, AiJob.Transport),
            ["JP_B75"] = (AiUse.Rare, AiJob.Bomber),
            ["jp_bg280_bomber"] = (AiUse.Rare, AiJob.Bomber),
            ["jp_superheavy_ground_test"] = (AiUse.Rare, AiJob.Transport),
            ["UFO"] = (AiUse.AceOnly, AiJob.Fighter),
            ["CFA44_Nosferatu"] = (AiUse.AceOnly, AiJob.Fighter),
            ["X02S_StrikeWyvern"] = (AiUse.AceOnly, AiJob.Fighter),
            ["ADA01B_Adler"] = (AiUse.AceOnly, AiJob.Fighter),
            ["ADF01_FALKEN"] = (AiUse.AceOnly, AiJob.Fighter),
            ["XFA27_Scarface"] = (AiUse.AceOnly, AiJob.Fighter),
            ["ADFX02_Morgan"] = (AiUse.AceOnly, AiJob.Fighter),
            ["ADF11F_Raven"] = (AiUse.AceOnly, AiJob.Fighter),
            ["XFA33B_Fenrir"] = (AiUse.AceOnly, AiJob.Fighter),
            ["MY_FR88_Peregrine"] = (AiUse.AceOnly, AiJob.Fighter),
            ["BS_Nightjar"] = (AiUse.AceOnly, AiJob.Fighter),
            ["PWMK1"] = (AiUse.AceOnly, AiJob.None),
            ["ADF11F_WeaponUAV"] = (AiUse.AceOnly, AiJob.Fighter),
            ["LVT_Belgorod"] = (AiUse.AceOnly, AiJob.None),
            ["LVT_Borei"] = (AiUse.AceOnly, AiJob.None),
            ["LVT_Columbia"] = (AiUse.AceOnly, AiJob.None),
            ["LVT_Ohio"] = (AiUse.AceOnly, AiJob.None),
            ["LVT_Leviathan"] = (AiUse.AceOnly, AiJob.None),
        };

        /// <summary>Variants that the pack hides.</summary>
        internal static readonly HashSet<string> HiddenAircraft = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "JP_FS20_A",
            "JP_FS20_AHS",
            "JP_FS20_CHS",
            "JP_FS20_T",
            "JP_FS20_NA",
            "JP_FS20_EX",
            "JP_FQ20_A",
            "JP_KR67_NGAD",
            "JP_KRB67_B",
            "JP_KR67_U",
            "JP_KR67_Z",
            "JP_KR67_EKT",
            "JP_C75V",
            "JP_C75S",
            "JP_KC75T",
        };

        /// <summary>Superplanes that a commander may earn.</summary>
        internal static readonly HashSet<string> EarnedAircraft = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ASFX_ShindenII",
            "baanish_praetor",
            "CFA44_Nosferatu",
            "X02S_StrikeWyvern",
            "ADA01B_Adler",
            "ADF01_FALKEN",
            "XFA27_Scarface",
            "ADFX02_Morgan",
            "ADF11F_Raven",
            "XFA33B_Fenrir",
        };

        /// <summary>Modded vehicles and the game's own ones that they may replace.</summary>
        internal static readonly Dictionary<string, string[]> StandsInFor = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Aryx_CRVL_1_Mortar"] = new[] { "LightTruck1_AT", "6x6_1_AT" },
            ["Aryx_CRVL_1_Recon"] = new[] { "LCV45", "Truck2-MRAP" },
            ["Aryx_ADLT_01"] = new[] { "MBT", "MBT1" },
            ["Aryx_FRCV_Artillery"] = new[] { "HLT-MART", "Truck2-MLRS" },
            ["Aryx_MC260_HLT-ML"] = new[] { "HLT-M" },
            ["Aryx_HeavyCEV"] = new[] { "HLT-E" },
            ["TankPack_Leopard1A5"] = new[] { "MBT" },
            ["TankPack_Gremlin"] = new[] { "UGV1_grenade", "LightTruck1_AT" },
            ["TankPack_M1A2"] = new[] { "MBT" },
            ["TankPack_BrahMos"] = new[] { "Truck2-MLRS" },
            ["TankPack_Shahed"] = new[] { "Truck2-MLRS" },
            ["TankPack_Pereh"] = new[] { "HLT-MART" },
            ["TankPack_T72B3"] = new[] { "MBT1" },
            ["TankPack_T90M"] = new[] { "MBT1" },
            ["TankPack_TOS1A"] = new[] { "Truck2-MLRS" },
            ["TankPack_Railgun"] = new[] { "MBT1" },
            ["TankPack_Behemoth"] = new[] { "MBT1" },
            ["TankPack_VanguardDrones"] = new[] { "AFV8_SAM" },
            ["TankPack_VanguardLaser"] = new[] { "AFV8_SAM" },
            ["TankPack_HLT_CP"] = new[] { "HLT-R" },
            ["TankPack_MSV_CP"] = new[] { "Truck2-R" },
            ["TankPack_DroneTruck"] = new[] { "Truck2-MLRS" },
            ["jp_afv8_ew"] = new[] { "AFV8_APC" },
            ["afv8_glcm75"] = new[] { "HLT-TBM" },
            ["jp_afv8_gmc"] = new[] { "MBT" },
            ["jp_afv8_lsv"] = new[] { "HLT-M" },
            ["jp_afv8_madgms"] = new[] { "AFV8_SAM" },
            ["JP_AFV8_NL98"] = new[] { "RadarSAM1" },
            ["jp_afv8_mrls60"] = new[] { "HLT-MART" },
            ["jp_afv8_mlrs_lr"] = new[] { "HLT-MART" },
            ["jp_afv8_rgm98"] = new[] { "HLT-MART" },
            ["jp_afv8_recon"] = new[] { "LCV45" },
            ["JP_AFV8_SPG127"] = new[] { "HLT-MART" },
            ["jp_afv8_dual30"] = new[] { "AFV8_IFV" },
            ["jp_aerosentry_57_2"] = new[] { "SPAAG1", "SPAAG2" },
            ["jp_anvil_30"] = new[] { "SPAAG1", "SPAAG2" },
            ["jp_anvil_twin57"] = new[] { "SPAAG1", "SPAAG2" },
            ["jp_lcv25_aa23"] = new[] { "LightTruck1_AA" },
            ["jp_lcv25_radar"] = new[] { "LightTruck1_AA" },
            ["jp_lcv45_anvil57"] = new[] { "6x6_1_AA" },
            ["jp_lcv45_mmr_s3"] = new[] { "6x6_1_AA" },
            ["jp_linebreaker_sam_t"] = new[] { "Linebreaker_SAM" },
            ["cwsp_Osa"] = new[] { "Linebreaker_SAM" },
            ["cwsp_Strela10"] = new[] { "Linebreaker_SAM" },
            ["cwsp_Buk"] = new[] { "RadarSAM1" },
            ["cwsp_Adats"] = new[] { "AFV8_SAM" },
            ["cwsp_Shilka"] = new[] { "SPAAG1", "SPAAG2" },
            ["baanish_hlt_flak155"] = new[] { "SPAAG2" },
        };

        /// <summary>The side a vehicle belongs to, where the one it replaces is used by both.</summary>
        internal static readonly Dictionary<string, string> VehicleSide = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["JP_AFV8_NL98"] = "Boscali",
            ["cwsp_Buk"] = "Primeva",
            ["cwsp_Shilka"] = "Primeva",
        };

        /// <summary>Vehicles that a side needs few of.</summary>
        internal static readonly HashSet<string> RareVehicles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "TankPack_BrahMos",
            "TankPack_Railgun",
            "TankPack_Behemoth",
            "TankPack_VanguardLaser",
            "TankPack_HLT_CP",
            "TankPack_MSV_CP",
            "TankPack_DroneTruck",
            "jp_afv8_ew",
            "afv8_glcm75",
            "jp_lcv25_radar",
            "baanish_hlt_flak155",
        };

        /// <summary>Older vehicles, for the start of a match.</summary>
        internal static readonly HashSet<string> EarlyVehicles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "TankPack_Leopard1A5",
            "TankPack_T72B3",
        };

        /// <summary>Vehicles whose weapons only work against ships.</summary>
        internal static readonly HashSet<string> ShipHunters = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "TankPack_BrahMos",
        };

        /// <summary>Ships of one side only.</summary>
        internal static readonly Dictionary<string, string> ShipSide = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["P_SuperCarrier1"] = "Primeva",
            ["P_Cruiser1"] = "Primeva",
            ["P_Ekranoplan1"] = "Primeva",
            ["P_Corvette1"] = "Primeva",
            ["P_DroneBoat1"] = "Primeva",
            ["Reasonix_Carrier004_Graybox"] = "Primeva",
            ["AdmiralGorshkov_FFG"] = "Primeva",
            ["Akizuki_DD"] = "Boscali",
            ["Gravely_DD"] = "Boscali",
            ["R91CharlesDeGaulle_CVN"] = "Boscali",
            ["Constellation_FFG"] = "Boscali",
            ["Cyclone_PB"] = "Boscali",
            ["Huaqing_BB"] = "Primeva",
            ["Liren_CG"] = "Primeva",
            ["Mogami_FFG"] = "Boscali",
            ["Shirane_DD"] = "Boscali",
            ["Takanami_DD"] = "Boscali",
            ["Ticonderoga_CG"] = "Boscali",
            ["Defiant_BB"] = "Boscali",
            ["Type022E_PB"] = "Primeva",
            ["Type052C_DD"] = "Primeva",
            ["Type052D_DD"] = "Primeva",
            ["Type053H_FFG"] = "Primeva",
            ["Type054A_FFG"] = "Primeva",
            ["Type054B_FFG"] = "Primeva",
            ["Type055_DD"] = "Primeva",
            ["Type056A_Corvette"] = "Primeva",
            ["Project956E_DD"] = "Primeva",
            ["Project956EM_DD"] = "Primeva",
            ["Missouri_BB"] = "Boscali",
            ["cwnp_Atlant1164"] = "Primeva",
            ["cwnp_Orlan1144"] = "Primeva",
            ["cwnp_Sarych956"] = "Primeva",
            ["cwnp_CG52"] = "Boscali",
            ["cwnp_DDG993"] = "Boscali",
            ["cwnp_CG47"] = "Boscali",
        };

        /// <summary>Ships for now and then.</summary>
        internal static readonly HashSet<string> RareShips = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Aryx_Battlecruiser1",
            "P_Ekranoplan1",
            "1509_Battleship1",
            "Huaqing_BB",
            "SuperAlsace_BB",
            "Teton_BB",
            "Defiant_BB",
            "Battlecruiser2000_CG",
            "Missouri_BB",
            "YamatoAegis_BB",
            "cwnp_Orlan1144",
        };

        /// <summary>Superweapons that a dock can launch.</summary>
        internal static readonly HashSet<string> EarnedShips = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "1509_Battleship1_N",
            "UT_K99B",
        };

        /// <summary>Superweapons that only a mission can place.</summary>
        internal static readonly HashSet<string> PlacedShips = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "P1112_Aigaion",
            "P1113_Kottos",
            "P1114_Gyges",
        };

        /// <summary>Ships that do nothing for a fleet.</summary>
        internal static readonly HashSet<string> UselessShips = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Aryx_SupplyShip1",
            "Aryx_USV1",
        };

        /// <summary>Ships built to find submarines.</summary>
        internal static readonly HashSet<string> SubmarineHunters = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "UT_DynamoS",
            "UT_Fathom",
        };

        /// <summary>Every submarine. Some count as aircraft in the game, others as ships.</summary>
        internal static readonly HashSet<string> Submarines = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "LVT_Belgorod",
            "LVT_Borei",
            "LVT_Columbia",
            "LVT_Ohio",
            "LVT_Leviathan",
            "UT_K99B",
            "UT_Maelstrom",
            "UT_Murmur",
            "UT_Scylla",
            "UT_Warden",
        };
    }
}
