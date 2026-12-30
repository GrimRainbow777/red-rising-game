namespace RedRising;

/// <summary>Written by tools/portraits/align.py. How far the eyes of every painted person lie to the right and below the common place, in thousandths of the picture,
/// and by how much the head has to grow to be as large as the others.</summary>
public static class PortraitEyes
{
    static Dictionary<string, (float Right, float Down, float Grow)>? all;
    public static (float Right, float Down, float Grow) Of(string picture) => (all ??= Table.Split('\n', StringSplitOptions.RemoveEmptyEntries).SelectMany(l => l.Split(", ")).Select(x => x.Split(' ')).ToDictionary(x => x[0], x => (int.Parse(x[1]) / 1000f, int.Parse(x[2]) / 1000f, int.Parse(x[3]) / 1000f))).GetValueOrDefault(picture, (0, 0, 1));
    const string Table = """
        augustus_f1_loyal -22 5 1060, augustus_f2_loyal 46 -17 920, augustus_f3_loyal -30 -11 980, augustus_f4_loyal 17 5 1000, augustus_f5_loyal -30 0 1000, augustus_f6_loyal 4 21 1100
        augustus_m1_loyal 7 -17 1080, augustus_m2_loyal -20 -8 1000, augustus_m3_loyal 8 0 1000, augustus_m4_loyal -19 17 1060, augustus_m5_loyal 14 -16 1000, augustus_m6_loyal -42 16 1000
        bellona_f1_loyal -28 -11 960, bellona_f2_loyal 32 3 1040, bellona_f3_loyal -40 -21 980, bellona_f4_loyal 17 3 1000, bellona_f5_loyal -27 -16 980, bellona_f6_loyal 7 13 1040
        bellona_m1_loyal 7 -8 1040, bellona_m2_loyal -23 -21 1000, bellona_m3_loyal 4 8 1040, bellona_m4_loyal -23 -5 1000, bellona_m5_loyal 11 -14 960, bellona_m6_loyal -56 8 980
        gold_1_loyal 4 10 1060, gold_2_loyal -20 -18 1000, gold_3_loyal 2 5 1020, gold_4_loyal -21 -11 940, julii_f1_loyal -21 17 1100, julii_f2_loyal 30 3 1000
        julii_f3_loyal -30 12 1080, julii_f4_loyal 18 -5 980, julii_f5_loyal -21 5 1100, julii_f6_loyal 7 17 1060, julii_m1_loyal 5 -26 1000, julii_m2_loyal -16 -27 1060
        julii_m3_loyal -2 -8 1000, julii_m4_loyal -27 3 1000, julii_m5_loyal 14 -16 1000, julii_m6_loyal -65 11 980, lune_f2_loyal 32 3 1020, lune_f3_loyal -38 -5 1040
        lune_f4_loyal 16 10 1080, lune_f5_loyal -26 0 1020, lune_f6_loyal 12 32 1140, lune_m1_loyal 4 -17 1100, lune_m2_loyal -23 0 1020, lune_m3_loyal 5 0 1000
        lune_m4_loyal -23 3 1020, lune_m5_loyal 13 -10 1060, lune_m6_loyal -55 5 1000, raa_f1_loyal -20 3 1020, raa_f2_loyal 35 3 1020, raa_f3_loyal -34 0 1060
        raa_f4_loyal 20 15 1020, raa_f5_loyal -30 -19 980, raa_f6_loyal 8 3 980, raa_m1_loyal 11 -8 1020, raa_m2_loyal -17 0 980, raa_m3_loyal 5 10 1020
        raa_m4_loyal -20 -8 1020, raa_m5_loyal 10 -12 1060, raa_m6_loyal -48 -3 1000, silver_1_loyal 8 0 980, silver_2_loyal -21 3 960, silver_3_loyal 4 2 1080
        steward_copper_loyal 30 11 980, steward_pink_loyal -17 0 1020, telemanus_f1_loyal -17 8 1020, telemanus_f2_loyal 36 0 1000, telemanus_f3_loyal -29 15 1020, telemanus_f4_loyal 30 -5 980
        telemanus_f5_loyal -27 -16 1000, telemanus_f6_loyal 4 28 1100, telemanus_m1_loyal 8 -19 980, telemanus_m2_loyal -24 3 980, telemanus_m3_loyal 8 -24 960, telemanus_m4_loyal -21 -5 960
        telemanus_m5_loyal 15 -24 960, telemanus_m6_loyal -48 3 1000
        """;
}
