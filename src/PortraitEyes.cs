namespace RedRising;

/// <summary>Written by tools/portraits/align.py. How far the eyes of every painted person lie to the right and below the common place, in thousandths of the picture,
/// and by how much the head has to grow to be as large as the others.</summary>
public static class PortraitEyes
{
    static Dictionary<string, (float Right, float Down, float Grow)>? all;
    public static (float Right, float Down, float Grow) Of(string picture) => (all ??= Table.Split('\n', StringSplitOptions.RemoveEmptyEntries).SelectMany(l => l.Split(", ")).Select(x => x.Split(' ')).ToDictionary(x => x[0], x => (int.Parse(x[1]) / 1000f, int.Parse(x[2]) / 1000f, int.Parse(x[3]) / 1000f))).GetValueOrDefault(picture, (0, 0, 1));
    const string Table = """
        augustus_f1_doubtful -69 -5 998, augustus_f1_hostile -19 15 998, augustus_f1_loyal -25 -12 998, augustus_f2_doubtful 11 -24 1052, augustus_f2_hostile 67 -11 1052, augustus_f2_loyal 53 -28 1052
        augustus_f3_doubtful -88 -23 987, augustus_f3_hostile -34 -9 987, augustus_f3_loyal -41 -28 987, augustus_f4_doubtful -19 -23 1012, augustus_f4_hostile 39 -8 1012, augustus_f4_loyal 28 -27 1012
        augustus_f5_doubtful -77 -30 1021, augustus_f5_hostile -28 -17 1021, augustus_f5_loyal -33 -34 1021, augustus_f6_doubtful -41 -20 1017, augustus_f6_hostile 22 -5 1017, augustus_f6_loyal 9 -25 1017
        augustus_m1_doubtful -33 -34 983, augustus_m1_hostile 25 -22 983, augustus_m1_loyal 14 -38 983, augustus_m2_doubtful -77 -32 957, augustus_m2_hostile -22 -17 957, augustus_m2_loyal -29 -36 957
        augustus_m3_doubtful -36 -30 997, augustus_m3_hostile 20 -16 997, augustus_m3_loyal 9 -34 997, augustus_m4_doubtful -77 -10 982, augustus_m4_hostile -22 2 982, augustus_m4_loyal -29 -14 982
        augustus_m5_doubtful -24 -35 1022, augustus_m5_hostile 36 -20 1022, augustus_m5_loyal 23 -39 1022, augustus_m6_doubtful -104 -24 1002, augustus_m6_hostile -53 -10 1002, augustus_m6_loyal -58 -29 1002
        bellona_f1_doubtful -74 -30 991, bellona_f1_hostile -20 -16 991, bellona_f1_loyal -28 -34 991, bellona_f2_doubtful 12 -22 1017, bellona_f2_hostile 70 -7 1017, bellona_f2_loyal 55 -25 1017
        bellona_f3_doubtful -87 -5 1013, bellona_f3_hostile -34 16 1013, bellona_f3_loyal -40 -11 1013, bellona_f4_doubtful -18 -21 994, bellona_f4_hostile 38 -7 994, bellona_f4_loyal 27 -25 994
        bellona_f5_doubtful -78 -27 1008, bellona_f5_hostile -28 -14 1008, bellona_f5_loyal -34 -31 1008, bellona_f6_doubtful -41 -19 1000, bellona_f6_hostile 21 -3 1000, bellona_f6_loyal 8 -24 1000
        bellona_m1_doubtful -33 -16 976, bellona_m1_hostile 25 -3 976, bellona_m1_loyal 13 -19 976, bellona_m2_doubtful -75 -17 992, bellona_m2_hostile -22 0 992, bellona_m2_loyal -28 -20 992
        bellona_m3_doubtful -36 -29 983, bellona_m3_hostile 20 -16 983, bellona_m3_loyal 9 -34 983, bellona_m4_doubtful -75 -21 984, bellona_m4_hostile -21 -6 984, bellona_m4_loyal -27 -25 984
        bellona_m5_doubtful -23 -35 995, bellona_m5_hostile 34 -21 995, bellona_m5_loyal 22 -39 995, bellona_m6_doubtful -105 -24 964, bellona_m6_hostile -53 -10 964, bellona_m6_loyal -58 -29 964
        blue_1_doubtful -32 -28 1026, blue_1_hostile 25 -14 1026, blue_2_doubtful -79 -34 1000, blue_2_hostile -23 -18 1000, blue_3_doubtful -37 -25 1014, blue_3_hostile 22 -10 1014
        blue_4_doubtful -79 -35 1055, blue_4_hostile -23 -19 1055, brown_1_doubtful -33 -27 1013, brown_1_hostile 27 -11 1013, brown_2_doubtful -65 -29 1020, brown_2_hostile -18 -16 1020
        brown_3_doubtful -37 -8 1005, brown_3_hostile 18 15 1005, brown_4_doubtful -69 -26 987, brown_4_hostile -19 -11 987, copper_1_doubtful -35 -31 1007, copper_1_hostile 27 -15 1007
        copper_1_loyal 15 -35 1007, copper_2_doubtful -71 -32 988, copper_2_hostile -20 -18 988, copper_2_loyal -26 -36 988, copper_3_doubtful -37 -7 1007, copper_3_hostile 24 15 1007
        copper_3_loyal 11 -13 1007, copper_4_doubtful -81 -38 995, copper_4_hostile -23 -22 995, copper_4_loyal -30 -42 995, gold_1_doubtful -32 -8 1008, gold_1_hostile 24 13 1008
        gold_1_loyal 13 -14 1008, gold_2_doubtful -76 -28 994, gold_2_hostile -22 -13 994, gold_2_loyal -29 -32 994, gold_3_doubtful -37 -26 1012, gold_3_hostile 23 -11 1012
        gold_3_loyal 10 -30 1012, gold_4_doubtful -76 -28 991, gold_4_hostile -22 -13 991, gold_4_loyal -28 -32 991, gray_1_doubtful -32 -25 998, gray_1_hostile 24 -11 998
        gray_1_loyal 13 -29 998, gray_2_doubtful -71 -36 1005, gray_2_hostile -21 -23 1005, gray_2_loyal -26 -40 1005, gray_3_doubtful -35 -24 1017, gray_3_hostile 18 -12 1017
        gray_3_loyal 7 -28 1017, gray_4_doubtful -67 -25 964, gray_4_hostile -18 -11 964, gray_4_loyal -23 -28 964, green_1_doubtful -33 -29 1022, green_1_hostile 26 -14 1022
        green_2_doubtful -78 -17 1007, green_2_hostile -23 -7 1007, green_3_doubtful -37 -25 1014, green_3_hostile 22 -10 1014, green_4_doubtful -79 6 928, green_4_hostile -23 19 928
        julii_f1_doubtful -72 -29 1008, julii_f1_hostile -20 -15 1008, julii_f1_loyal -26 -33 1008, julii_f2_doubtful 11 -24 1049, julii_f2_hostile 69 -10 1049, julii_f2_loyal 54 -28 1049
        julii_f3_doubtful -85 -24 1005, julii_f3_hostile -33 -11 1005, julii_f3_loyal -39 -29 1005, julii_f4_doubtful -17 -24 1021, julii_f4_hostile 37 -10 1021, julii_f4_loyal 26 -27 1021
        julii_f5_doubtful -76 -15 1018, julii_f5_hostile -28 7 1018, julii_f5_loyal -33 -22 1018, julii_f6_doubtful -40 -18 988, julii_f6_hostile 19 -4 988, julii_f6_loyal 7 -23 988
        julii_m1_doubtful -31 -32 1001, julii_m1_hostile 23 -19 1001, julii_m1_loyal 12 -36 1001, julii_m2_doubtful -75 -25 1022, julii_m2_hostile -22 -12 1022, julii_m2_loyal -28 -28 1022
        julii_m3_doubtful -37 -33 993, julii_m3_hostile 22 -19 993, julii_m3_loyal 9 -37 993, julii_m4_doubtful -76 -24 980, julii_m4_hostile -22 -9 980, julii_m4_loyal -28 -28 980
        julii_m5_doubtful -23 -32 1001, julii_m5_hostile 33 -19 1001, julii_m5_loyal 21 -36 1001, julii_m6_doubtful -101 -25 1006, julii_m6_hostile -51 -11 1006, julii_m6_loyal -56 -29 1006
        lune_f1_doubtful -73 -32 998, lune_f1_hostile -20 -18 998, lune_f1_loyal -27 -36 998, lune_f2_doubtful 13 -22 1005, lune_f2_hostile 72 -8 1005, lune_f2_loyal 57 -26 1005
        lune_f3_doubtful -91 -3 1034, lune_f3_hostile -35 19 1034, lune_f3_loyal -42 -10 1034, lune_f4_doubtful -17 -23 1000, lune_f4_hostile 38 -9 1000, lune_f4_loyal 27 -26 1000
        lune_f5_doubtful -77 -31 1036, lune_f5_hostile -28 -17 1036, lune_f5_loyal -33 -34 1036, lune_f6_doubtful -43 -24 991, lune_f6_hostile 23 -8 991, lune_f6_loyal 9 -29 991
        lune_m1_doubtful -34 -33 991, lune_m1_hostile 27 -18 991, lune_m1_loyal 14 -37 991, lune_m2_doubtful -76 -34 1002, lune_m2_hostile -22 -19 1002, lune_m2_loyal -28 -38 1002
        lune_m3_doubtful -37 -29 975, lune_m3_hostile 21 -15 975, lune_m3_loyal 9 -33 975, lune_m4_doubtful -78 -28 994, lune_m4_hostile -23 -12 994, lune_m4_loyal -29 -32 994
        lune_m5_doubtful -23 -34 989, lune_m5_hostile 33 -20 989, lune_m5_loyal 21 -38 989, lune_m6_doubtful -103 -26 977, lune_m6_hostile -52 -12 977, lune_m6_loyal -57 -30 977
        obsidian_1_doubtful -34 -9 941, obsidian_1_hostile 28 6 941, obsidian_1_loyal 16 -13 941, obsidian_2_doubtful -77 5 862, obsidian_2_hostile -22 20 862, obsidian_2_loyal -27 1 862
        obsidian_3_doubtful -42 -11 923, obsidian_3_hostile 22 5 923, obsidian_3_loyal 9 -16 923, obsidian_4_doubtful -82 -1 873, obsidian_4_hostile -22 15 873, obsidian_4_loyal -29 -5 873
        orange_1_doubtful -33 -29 1020, orange_1_hostile 25 -14 1020, orange_2_doubtful -67 -32 986, orange_2_hostile -18 -19 986, orange_3_doubtful -37 -28 1028, orange_3_hostile 22 -14 1028
        orange_4_doubtful -77 -33 1002, orange_4_hostile -21 -16 1002, pink_1_doubtful -31 -31 1008, pink_1_hostile 25 -17 1008, pink_1_loyal 14 -35 1008, pink_2_doubtful -70 -15 975
        pink_2_hostile -20 -4 975, pink_2_loyal -25 -19 975, pink_3_doubtful -35 -1 1015, pink_3_hostile 19 20 1015, pink_3_loyal 8 -7 1015, pink_4_doubtful -72 -32 980
        pink_4_hostile -20 -17 980, pink_4_loyal -25 -35 980, raa_f1_doubtful -68 -32 1021, raa_f1_hostile -18 -18 1021, raa_f1_loyal -25 -35 1021, raa_f2_doubtful 12 -27 1009
        raa_f2_hostile 72 -12 1009, raa_f2_loyal 57 -30 1009, raa_f3_doubtful -85 -25 1007, raa_f3_hostile -33 -11 1007, raa_f3_loyal -40 -29 1007, raa_f4_doubtful -18 -20 985
        raa_f4_hostile 38 -6 985, raa_f4_loyal 27 -24 985, raa_f5_doubtful -77 -30 1001, raa_f5_hostile -28 -16 1001, raa_f5_loyal -33 -34 1001, raa_f6_doubtful -42 -24 1002
        raa_f6_hostile 23 -8 1002, raa_f6_loyal 9 -29 1002, raa_m1_doubtful -32 -4 994, raa_m1_hostile 24 6 994, raa_m1_loyal 13 -9 994, raa_m2_doubtful -74 -29 1008
        raa_m2_hostile -21 -14 1008, raa_m2_loyal -27 -33 1008, raa_m3_doubtful -38 -32 975, raa_m3_hostile 22 -17 975, raa_m3_loyal 10 -37 975, raa_m4_doubtful -74 -29 960
        raa_m4_hostile -21 -14 960, raa_m4_loyal -27 -32 960, raa_m5_doubtful -24 -37 981, raa_m5_hostile 36 -22 981, raa_m5_loyal 23 -41 981, raa_m6_doubtful -106 -10 976
        raa_m6_hostile -53 10 976, raa_m6_loyal -59 -15 976, red_1_doubtful -35 -35 1006, red_1_hostile 27 -19 1006, red_1_loyal 15 -39 1006, red_2_doubtful -74 -34 954
        red_2_hostile -21 -19 954, red_2_loyal -27 -37 954, red_3_doubtful -39 -33 976, red_3_hostile 25 -17 976, red_3_loyal 12 -38 976, red_4_doubtful -74 -21 966
        red_4_hostile -21 -5 966, red_4_loyal -27 -23 966, silver_1_doubtful -32 -8 1006, silver_1_hostile 24 11 1006, silver_1_loyal 13 -13 1006, silver_2_doubtful -74 -32 999
        silver_2_hostile -21 -17 999, silver_2_loyal -27 -35 999, silver_3_doubtful -39 -25 1021, silver_3_hostile 22 -10 1021, silver_3_loyal 10 -30 1021, silver_4_doubtful -67 -26 999
        silver_4_hostile -18 -12 999, silver_4_loyal -23 -29 999, steward_copper_doubtful -7 -32 1003, steward_copper_hostile 51 -18 1003, steward_copper_loyal 38 -36 1003, steward_pink_doubtful -67 -29 1048
        steward_pink_hostile -17 -15 1048, steward_pink_loyal -22 -32 1048, telemanus_f1_doubtful -67 -29 995, telemanus_f1_hostile -18 -16 995, telemanus_f1_loyal -24 -33 995, telemanus_f2_doubtful 11 -20 974
        telemanus_f2_hostile 68 -7 974, telemanus_f2_loyal 54 -24 974, telemanus_f3_doubtful -85 -25 995, telemanus_f3_hostile -33 -11 995, telemanus_f3_loyal -39 -30 995, telemanus_f4_doubtful -17 -19 969
        telemanus_f4_hostile 37 -5 969, telemanus_f4_loyal 27 -23 969, telemanus_f5_doubtful -76 -29 1015, telemanus_f5_hostile -28 -16 1015, telemanus_f5_loyal -33 -33 1015, telemanus_f6_doubtful -39 -18 1012
        telemanus_f6_hostile 19 -4 1012, telemanus_f6_loyal 7 -23 1012, telemanus_m1_doubtful -35 -18 898, telemanus_m1_hostile 27 -2 898, telemanus_m1_loyal 14 -22 898, telemanus_m2_doubtful -76 -16 883
        telemanus_m2_hostile -21 -1 883, telemanus_m2_loyal -27 -20 883, telemanus_m3_doubtful -37 34 905, telemanus_m3_hostile 19 44 905, telemanus_m3_loyal 7 32 905, telemanus_m4_doubtful -74 -8 912
        telemanus_m4_hostile -20 6 912, telemanus_m4_loyal -26 -11 912, telemanus_m5_doubtful -25 -26 904, telemanus_m5_hostile 37 -11 904, telemanus_m5_loyal 23 -30 904, telemanus_m6_doubtful -107 -7 940
        telemanus_m6_hostile -54 7 940, telemanus_m6_loyal -59 -12 940, violet_1_doubtful -33 -28 1012, violet_1_hostile 26 -13 1012, violet_2_doubtful -80 4 997, violet_2_hostile -23 15 997
        violet_3_doubtful -38 -26 1031, violet_3_hostile 24 -11 1031, violet_4_doubtful -75 -36 982, violet_4_hostile -21 -20 982, white_1_doubtful -34 -28 982, white_1_hostile 26 -13 982
        white_2_doubtful -78 -32 1022, white_2_hostile -23 -17 1022, white_3_doubtful -37 -26 1021, white_3_hostile 22 -11 1021, white_4_doubtful -75 -35 1012, white_4_hostile -21 -19 1012
        yellow_1_doubtful -33 -26 1025, yellow_1_hostile 23 -12 1025, yellow_2_doubtful -76 -30 1005, yellow_2_hostile -22 -15 1005, yellow_3_doubtful -35 -24 1024, yellow_3_hostile 19 -11 1024
        yellow_4_doubtful -73 -32 1002, yellow_4_hostile -20 -17 1002
        """;
}
