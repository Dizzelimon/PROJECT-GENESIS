namespace Genesis
{
    public static partial class Models
    {
        public delegate void Facade(Voxels mesh, House house, float x, float y, float z);
        static readonly System.Collections.Generic.Dictionary<Structure, Facade> variants =
            new System.Collections.Generic.Dictionary<Structure, Facade>();
        public static void Register(Structure kind, Facade variant) => variants[kind] = variant;
        public static void Building(Voxels m, House h, float x, float y, float z, int seed = 0)
        {
            void B(float a, float b, float c, float w, float t, float d, int col) => m.Box(x + a, y + b, z + c, w, t, d, col);
            const int timber = 0x6a432f, oak = 0xb17a46, stone = 0x918b81;
            m.surface = 0;
            if (variants.TryGetValue(h.kind, out var custom))
            {
                custom(m, h, x, y, z);
                m.surface = 0;
                return;
            }
            switch (h.kind)
            {
                case Structure.Hearth:
                    for (int i = -1; i <= 1; i++)
                        for (int j = -1; j <= 1; j++)
                            if (i != 0 || j != 0)
                                B(i * .47f, 0, j * .47f, .46f, .23f, .46f, stone);
                    B(0, 0, 0, .33f, .23f, 1.21f, timber);
                    B(0, .18f, 0, 1.35f, .2f, .34f, oak);
                    m.surface = Voxels.Flame;
                    B(0, .33f, 0, .56f, .59f, .51f, 0xff681d);
                    B(.1f, .5f, -.2f, .24f, .68f, .27f, 0xffd568);
                    m.surface = 0;
                    for (int i = -1; i <= 1; i += 2)
                        B(i * 1.29f, .03f, 0, .38f, .37f, 2, oak);
                    return;
                case Structure.Well:
                    for (int i = -1; i <= 1; i += 2)
                    {
                        B(i * .7f, 0, 0, .34f, .78f, 1.68f, stone);
                        B(0, 0, i * .7f, 1.1f, .78f, .34f, 0xb3a99a);
                        B(i * .7f, .77f, 0, .15f, 1.29f, .19f, timber);
                    }
                    B(0, .55f, 0, 1.1f, .04f, 1.1f, 0x4695ad);
                    B(0, 1.83f, 0, 1.55f, .13f, .13f, oak);
                    B(0, .80f, 0, .29f, .29f, .29f, oak);
                    B(0, .97f, 0, .035f, .97f, .04f, timber);
                    B(0, 2, 0, 2.1f, .22f, 1.58f, 0x487676);
                    B(0, 2.21f, 0, 2.1f, .24f, .8f, 0x578586);
                    return;
                case Structure.Field:
                    B(0, 0, .39f, 4.42f, .08f, 3.65f, 0x704830);
                    for (int r = -3; r <= 3; r++)
                    {
                        B(r * .59f, .08f, .39f, .41f, .09f, 3.53f, 0x975e39);
                        if (h.growth <= 0) continue;
                        m.surface = Voxels.Crop;
                        for (int j = -3; j <= 3; j++)
                        {
                            uint hash = Dice.Hash(seed + h.id, r, j);
                            float s = .08f + Growth(h) * .063f + hash % 9 * .011f;
                            float dx = r * .59f + ((int)(hash % 7) - 3) * .024f, dz = .39f + j * .48f;
                            int straw = h.growth < 225 ? 0x85aa43 : 0xe7a735;
                            B(dx, .17f, dz, .12f, s, .12f, straw);
                            B(dx + .1f, .17f, dz + .09f, .079f, s * .75f, .095f, straw);
                            if (h.growth >= 225)
                                B(dx, .17f + s, dz, .16f, .19f, .15f, h.growth >= 300 ? 0xffdf7c : 0xeac254);
                        }
                        m.surface = 0;
                    }
                    for (int i = -2; i <= 2; i++)
                        B(i, 0, 2.26f, .15f, .78f, .15f, timber);
                    B(0, .4f, 2.26f, 4.35f, .13f, .11f, oak);
                    return;
                case Structure.Site:
                case Structure.Depot:
                case Structure.Home:
                    Cottage(m, h, x, y, z, seed);
                    break;
                default:
                    B(0, 0, 0, 2.7f, .35f, 2.7f, stone);
                    B(0, .35f, 0, 2.45f, 1.64f, 2.45f, oak);
                    B(0, 1.99f, 0, 2.88f, .32f, 2.88f, timber);
                    break;
            }
        }

        public static int Growth(House h) => h.growth <= 0 ? 0 : 1 + System.Math.Min(12, h.growth / 25);
        public static int Coat(int k) => new[] { 0xa64838, 0x368a84, 0x536cb0, 0xd39838, 0x78538a, 0x63763f }[k % 6];
        public static int Skin(int k) => k % 3 == 0 ? 0xb6704d : 0xf4bf8b;
        public static int Hair(int k) => k % 4 == 0 ? 0xc68443 : k % 4 == 1 ? 0x59372a : 0x382a29;
        public static Voxels Actor(int k, int step, Species? animal = null)
        {
            var m = new Voxels();
            if (animal.HasValue)
            {
                bool wool = animal == Species.Sheep;
                int fur = wool ? 0xffefd0 : animal == Species.Fox ? 0xd3692b : animal == Species.Boar ? 0x594034 : 0xa66940;
                m.Box(0, .27f, 0, .54f, .49f, .84f, fur);
                m.Box(0, .49f, .47f, .37f, .37f, .39f, wool ? 0x5c4a41 : fur);
                for (int i = -1; i <= 1; i += 2)
                {
                    m.Box(i * .15f, .69f, .667f, .053f, .055f, .03f, 0x271e21);
                    m.Box(i * .18f, .81f, .46f, .11f, animal == Species.Hare ? .31f : .13f, .11f, fur);
                    for (int j = -1; j <= 1; j += 2)
                        m.Box(i * .17f, 0, j * .27f, .12f, .3f, .14f, 0x4d352b);
                }
                return m;
            }
            int coat = Coat(k), skin = Skin(k), hair = Hair(k);
            for (int i = -1; i <= 1; i += 2)
            {
                m.Box(i * .099f, 0, i * step * .089f, .164f, .42f, .19f, 0x493537);
                m.Box(i * .25f, .49f, -i * step * .073f, .136f, .32f, .17f, coat);
                m.Box(i * .25f, .4f, -i * step * .073f, .13f, .14f, .15f, skin);
                m.Box(i * .097f, 1.03f, .204f, .054f, .065f, .033f, 0x2d2330);
            }
            m.Box(0, .36f, 0, .39f, .54f, .29f, coat);
            m.Box(0, .48f, 0, .41f, .065f, .31f, 0x654328);
            m.Box(0, .83f, 0, .416f, .08f, .32f, 0xf5daab);
            m.Box(0, .91f, 0, .39f, .34f, .39f, skin);
            m.Box(0, 1.22f, 0, .44f, .15f, .44f, hair);
            m.Box(0, 1.04f, -.164f, .435f, .21f, .14f, hair);
            if (k % 3 == 1)
                m.Box(0, 1.27f, 0, .6f, .064f, .61f, 0xe5b963);
            return m;
        }
    }
}
