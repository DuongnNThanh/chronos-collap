// SINH TU DONG boi tools/gen_man2_assets.py - dung sua tay. Cau do bang gac (px cua anh canh_tay_rach 2752x1536).
public static class Man2GauzeData
{
    public struct Piece { public int id; public string sprite; public int x0, y0, w, h; }
    public struct Decoy { public string sprite; public int w, h; }
    public const string SlotsSprite = "gaze_khe";
    public const int SlotsX0 = 804, SlotsY0 = 403, SlotsW = 1660, SlotsH = 529;
    public static readonly Piece[] Pieces =
    {
        new Piece { id = 1, sprite = "gaze_1", x0 = 806, y0 = 477, w = 475, h = 340 },
        new Piece { id = 2, sprite = "gaze_2", x0 = 1189, y0 = 576, w = 321, h = 334 },
        new Piece { id = 3, sprite = "gaze_3", x0 = 1239, y0 = 405, w = 442, h = 272 },
        new Piece { id = 4, sprite = "gaze_4", x0 = 1478, y0 = 574, w = 335, h = 356 },
        new Piece { id = 5, sprite = "gaze_5", x0 = 1628, y0 = 430, w = 440, h = 281 },
        new Piece { id = 6, sprite = "gaze_6", x0 = 1788, y0 = 581, w = 346, h = 343 },
        new Piece { id = 7, sprite = "gaze_7", x0 = 1985, y0 = 464, w = 477, h = 380 },
    };
    public static readonly Decoy[] Decoys =
    {
        new Decoy { sprite = "gaze_x1", w = 310, h = 189 },
        new Decoy { sprite = "gaze_x2", w = 254, h = 282 },
    };
}
