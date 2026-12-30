namespace Genesis
{
    public static class Models
    {
        public static void Building(Voxels m, House h, float x, float y, float z)
        {
            void B(float a, float b, float c, float w, float t, float d, int col) => m.Box(x + a, y + b, z + c, w, t, d, col);
            const int timber = 0x6a432f, oak = 0xb17a46, stone = 0x918b81;
            switch (h.kind)
            {
                case Structure.Hearth:
                    for (int i = -1; i <= 1; i++)
                        for (int j = -1; j <= 1; j++)
                            if (i != 0 || j != 0)
                                B(i * .47f, 0, j * .47f, .46f, .23f, .46f, stone);
                    B(0, 0, 0, .33f, .23f, 1.21f, timber);
                    B(0, .18f, 0, 1.35f, .2f, .34f, oak);
                    B(0, .33f, 0, .56f, .59f, .51f, 0xff681d);
                    B(.1f, .5f, -.2f, .24f, .68f, .27f, 0xffd568);
                    for (int i = -1; i <= 1; i += 2)
                        B(i * 1.65f, .03f, 0, .38f, .37f, 2, oak);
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
                    B(0, .97f, 0, .035f, .97f, .04f, timber);
                    B(0, 2, 0, 2.1f, .22f, 1.58f, 0x487676);
                    B(0, 2.21f, 0, 2.1f, .24f, .8f, 0x578586);
                    return;
                case Structure.Field:
                    B(0, 0, 0, 4.42f, .08f, 3.8f, 0x704830);
                    for (int r = -3; r <= 3; r++)
                    {
                        B(r * .59f, .08f, 0, .41f, .09f, 3.61f, 0x9e673d);
                        if (h.growth > 0)
                            for (int j = -3; j <= 3; j++)
                            {
                                float s = .08f + h.growth * .0019f;
                                B(r * .59f, .17f, j * .51f, .19f, s, .21f, h.growth < 225 ? 0x91b344 : 0xe9b544);
                                if (h.growth > 225)
                                    B(r * .59f, .17f + s, j * .51f, .24f, .17f, .27f, 0xffdc76);
                            }
                    }
                    for (int i = -2; i <= 2; i++)
                        B(i, 0, 1.98f, .15f, .78f, .15f, timber);
                    B(0, .4f, 1.98f, 4.35f, .13f, .11f, oak);
                    return;
            }
            float width = 3.1f + h.style % 5 * .24f, height = 1.89f + (h.style / 7) % 3 * .23f;
            int wall = h.style % 3 == 0 ? 0xc17b4e : h.style % 3 == 1 ? 0xeed3a0 : 0xb1aaa0;
            int roof = h.kind == Structure.Depot ? 0x377776 : h.style % 4 == 0 ? 0x647585 : h.style % 4 == 1 ? 0xa64b31 : h.style % 4 == 2 ? 0xc7653e : 0xd19a48;
            B(0, 0, 0, width + .24f, .31f, 3.4f, stone);
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    B(i * width * .48f, .3f, j * 1.51f, .19f, h.kind == Structure.Site ? .41f + h.progress * .45f : height, .23f, timber);
            if (h.kind == Structure.Site)
            {
                for (int i = 0; i <= h.progress; i++)
                    B(0, .33f + i * .21f, 1, 2.8f, .19f, .3f, oak);
                return;
            }
            B(0, .31f, 0, width, height, 3, wall);
            for (int j = -1; j <= 1; j += 2)
            {
                B(0, height - .07f, j * 1.51f, width, .12f, .09f, timber);
                for (int i = -1; i <= 1; i += 2)
                {
                    B(i * width * .31f, .85f, j * 1.52f, .61f, .75f, .1f, timber);
                    B(i * width * .31f, .95f, j * 1.58f, .44f, .56f, .05f, 0xffc566);
                    B(i * width * .31f, .94f, j * 1.62f, .063f, .6f, .06f, oak);
                    B(i * width * .31f, .78f, j * 1.61f, .8f, .09f, .23f, oak);
                }
            }
            B(0, .3f, -1.55f, .78f, 1.48f, .14f, timber);
            B(0, .32f, -1.64f, .57f, 1.31f, .08f, oak);
            B(.18f, .9f, -1.7f, .09f, .09f, .08f, 0xefbc43);
            B(0, .01f, -1.82f, 1.22f, .19f, .54f, stone);
            for (int i = 0; i < 6; i++)
                B(0, height + .28f + i * .26f, 0, width + .64f, .28f, 4 - i * .64f, Voxels.Dye(roof, .88f + i * .045f));
            B(0, height + 1.83f, 0, width + .78f, .16f, .32f, timber);
            B(width * .29f, height + .5f, .56f, .49f, 1.8f, .52f, 0x886354);
            B(width * .29f, height + 2.25f, .56f, .62f, .18f, .64f, stone);
            if (h.kind == Structure.Depot)
                for (int i = 0; i < 3; i++)
                    B(-1.5f + i * .64f, 0, -1.99f, .61f, .61f, .61f, oak);
        }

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
