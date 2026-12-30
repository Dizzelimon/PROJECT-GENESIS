namespace Genesis
{
    public static partial class Models
    {
        static readonly int[] render = { 0xcf8056, 0xeecf96, 0xbec5af, 0xe0ab70 };
        static readonly int[] tiles = { 0x616d83, 0xa64634, 0xcb623d, 0xd39742 };
        public static int Variant(House h, int seed) => (int)(Dice.Hash(seed, h.style, h.id) % 12);
        public static float Eaves(House h, int seed) => h.kind == Structure.Depot ? 2.71f : 2.08f + Variant(h, seed) % 3 * .19f;
        public static int Stock(int n, int unit) => n <= 0 ? 0 : System.Math.Min(6, 1 + (n - 1) / unit);

        public static void Stores(Voxels m, int food, int wood, int stone)
        {
            for (int i = 0; i < Stock(food, 32); i++)
            {
                float z = -.89f + i % 3 * .55f, y = i / 3 * .44f;
                m.Box(-1.83f, y, z, .5f, .44f, .48f, 0xc98d46);
                m.Box(-1.83f, y + .26f, z, .52f, .06f, .5f, 0x644233);
                m.Box(-1.83f, y + .44f, z, .31f, .04f, .32f, 0xffda73);
            }
            for (int i = 0; i < Stock(wood, 8); i++)
                m.Box(1.72f + i % 2 * .33f, i / 2 * .29f, -.34f, .31f, .29f, 1.49f, i % 2 == 0 ? 0x95633b : 0xb87c46);
            for (int i = 0; i < Stock(stone, 6); i++)
                m.Box(1.82f, i / 2 * .32f, .78f + i % 2 * .46f, .55f, .31f, .42f, 0x968e89);
        }

        static void Cottage(Voxels m, House h, float x, float y, float z, int seed)
        {
            const int beam = 0x633e2e, board = 0xab7140, slate = 0x91857a;
            int k = Variant(h, seed);
            bool depot = h.kind == Structure.Depot;
            float top = Eaves(h, seed);
            int clay = depot ? 0x98603d : render[k % 4], roof = depot ? 0x327677 : tiles[(k / 3 + k / 2) % 4];
            void B(float a, float b, float c, float w, float t, float d, int col) =>
                m.Box(x + a, y + b, z + c, w, t, d, col);
            B(0, 0, 0, 2.96f, .23f, 2.94f, slate);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    B(i * 1.34f, .22f, j * 1.32f, .2f, h.kind == Structure.Site ? .35f + .54f * h.progress : top, .2f, beam);
            if (h.kind == Structure.Site)
            {
                for (int i = 0; i < 1 + h.progress * 2; i++)
                {
                    B(0, .23f + i * .24f, 1.31f, 2.5f, .23f, .18f, board);
                    B(-1.31f, .23f + i * .24f, 0, .2f, .23f, 2.5f, board);
                }
                if (h.progress >= 3) B(0, 2.11f, 0, 3.24f, .18f, 3.1f, beam);
                return;
            }
            B(0, .23f, 0, 2.69f, top - .23f, 2.65f, clay);
            for (int i = -1; i <= 1; i += 2)
            {
                B(0, top - .18f, i * 1.35f, 2.85f, .16f, .13f, beam);
                B(i * 1.35f, top - .18f, 0, .13f, .16f, 2.72f, beam);
                for (int j = -1; j <= 1; j += 2)
                {
                    if (depot && j < 0) continue;
                    float a = i * .88f;
                    B(a, .74f, j * 1.35f, .5f, .78f, .08f, beam);
                    m.surface = Voxels.Pane;
                    B(a, .83f, j * 1.4f, .39f, .59f, .035f, 0xffbe64);
                    m.surface = 0;
                    B(a, .82f, j * 1.43f, .045f, .62f, .04f, beam);
                    B(a, 1.1f, j * 1.43f, .4f, .05f, .04f, beam);
                    B(a, .73f, j * 1.42f, .73f, .08f, .15f, board);
                    B(a + i * .28f, .81f, j * 1.41f, .15f, .64f, .065f, k % 2 == 0 ? roof : 0x497979);
                }
                for (int n = 0; n < 3; n++)
                    B(i * 1.35f, .29f + n * .15f, 0, .065f, .14f, 2.47f, Voxels.Dye(board, .93f + .06f * n));
                if (!depot)
                {
                    B(i * 1.36f, .76f, 0, .12f, 1.19f, .12f, beam);
                    B(i * 1.96f, 0, 1.74f, .13f, .71f, .13f, beam);
                    B(i * 1.36f, .4f, 1.74f, 1.18f, .14f, .13f, board);
                }
            }
            float door = depot ? 1.56f : .76f;
            B(0, .16f, -1.36f, door + .14f, 1.63f, .1f, beam);
            for (int i = 0; i < 4; i++)
                B(door * (i - 1.5f) / 4, .18f, -1.43f, door * .236f, 1.49f, .06f, Voxels.Dye(board, .94f + i * .035f));
            B(.21f, .89f, -1.49f, .076f, .076f, .06f, 0xf3b24e);
            B(0, .01f, -1.56f, door + .34f, .14f, .43f, slate);
            B(0, 1.78f, -1.54f, door + .49f, .13f, .62f, roof);
            B(-.53f, 1.48f, -1.62f, .17f, .3f, .16f, beam);
            m.surface = Voxels.Pane;
            B(-.53f, 1.53f, -1.63f, .19f, .16f, .18f, 0xffb54d);
            m.surface = 0;
            for (int i = 0; i < 6; i++)
            {
                float d = 3.31f - .54f * i, b = top + i * .22f;
                float w = 3.46f - (k % 3 == 1 && !depot ? .38f * i : 0);
                if (k % 3 == 2 && !depot) B(0, b, 0, d, .23f, w, Voxels.Dye(roof, .89f + i * .043f));
                else B(0, b, 0, w, .23f, d, Voxels.Dye(roof, .89f + i * .043f));
            }
            if (depot)
            {
                B(0, 1.98f, -1.36f, 1.86f, .37f, .1f, beam);
                for (int i = -2; i <= 2; i++) B(i * .31f, 2.04f, -1.43f, .12f, .25f, .07f, 0xe8b450);
                return;
            }
            B(.83f, top, .52f, .4f, 1.63f, .42f, 0x935949);
            B(.83f, top + 1.58f, .52f, .51f, .15f, .54f, slate);
            for (int i = 0; i < 5; i++)
                B(-1.68f - i % 2 * .27f, i / 2 * .21f, .41f, .26f, .21f, 1.18f, i % 2 == 0 ? board : beam);
            B(1.8f, 0, -.77f, .45f, .39f, .45f, board);
            B(1.8f, .31f, -.77f, .48f, .06f, .48f, beam);
        }
    }
}
