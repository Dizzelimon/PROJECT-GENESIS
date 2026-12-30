namespace Genesis
{
    public enum Part { Body, Boot, Sleeve, Tool, Bundle, Logs, Ore, Fur, Muzzle, Hoof }

    public static partial class Models
    {
        public static int Look(Person p) => (int)(Dice.Hash(p.look, p.id, 0) % 12);
        public static int Stage(int age) => age < 15 ? 0 : age < 60 ? 1 : 2;
        public static int Locks(int k, int stage) => stage == 2 ? 0xbdb6a8 : Hair(k);
        public static bool Cap(Job job) => job == Job.Farmer || job == Job.Builder || job == Job.Shepherd;
        public static int Hat(Job job) => job == Job.Farmer ? 0xe9b754 : job == Job.Shepherd ? 0x526359 : 0x944638;
        public static Part? Cargo(Person p) => p.grain > 0 || p.food > 0 ? Part.Bundle : p.wood > 0 ? Part.Logs : p.stone > 0 ? Part.Ore : (Part?)null;

        // Origins are the local joint pivots. These parts are shared by all instances.
        public static Voxels Piece(Part part, int k, Job job, Species animal, int stage)
        {
            var m = new Voxels();
            int coat = Coat(k), skin = Skin(k), hair = Locks(k, stage);
            const int hide = 0x58372a, iron = 0xa6b8bf, handle = 0xa26b39;
            int fur = animal == Species.Sheep ? 0xffefd0 : animal == Species.Fox ? 0xd3692b : animal == Species.Boar ? 0x594034 : 0xa66940;
            switch (part)
            {
                case Part.Body:
                    m.Box(0, .36f, 0, .39f, .54f, .29f, coat);
                    m.Box(0, .48f, 0, .41f, .065f, .31f, hide);
                    m.Box(0, .49f, .16f, .09f, .054f, .025f, 0xe1b453);
                    m.Box(0, .83f, 0, .416f, .08f, .32f, 0xf5daab);
                    m.Box(-.11f, .68f, .15f, .076f, .16f, .027f, 0xf5daab);
                    m.Box(0, .43f, -.17f, .43f, .43f, .09f, Voxels.Dye(coat, .73f));
                    float head = stage == 0 ? .45f : .39f;
                    m.Box(0, .91f, 0, head, .34f, head, skin);
                    m.Box(0, 1.22f, 0, head + .045f, .15f, head + .045f, hair);
                    m.Box(0, 1.02f, -.18f, head + .03f, .24f, .14f, hair);
                    if (k % 3 == 0) m.Box(0, .86f, -.24f, .13f, .32f, .12f, hair);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        m.Box(i * .097f, 1.03f, head / 2, .054f, .065f, .033f, 0x2d2330);
                        m.Box(i * head / 2, k % 2 == 0 ? 1.11f : .98f, -.035f, .062f, k % 2 == 0 ? .15f : .28f, .26f, hair);
                    }
                    if (Cap(job))
                    {
                        float brim = job == Job.Farmer ? .68f : .52f;
                        m.Box(0, 1.27f, 0, brim, .064f, brim, Hat(job));
                        m.Box(0, 1.33f, 0, .43f, .135f, .43f, Hat(job));
                        m.Box(0, 1.34f, 0, .45f, .042f, .45f, hide);
                    }
                    break;
                case Part.Boot:
                    m.Box(0, -.36f, 0, .16f, .36f, .18f, 0x493537);
                    m.Box(0, -.42f, .034f, .17f, .15f, .24f, hide);
                    break;
                case Part.Sleeve:
                    m.Box(0, -.29f, 0, .136f, .34f, .17f, coat);
                    m.Box(0, -.32f, 0, .15f, .068f, .18f, Voxels.Dye(coat, .68f));
                    m.Box(0, -.41f, 0, .13f, .115f, .15f, skin);
                    break;
                case Part.Tool:
                    m.Box(0, -.36f, .11f, .053f, .055f, .55f, handle);
                    if (job == Job.Farmer || job == Job.Shepherd)
                    {
                        int c = job == Job.Farmer ? iron : handle;
                        m.Box(0, -.4f, .39f, .05f, .21f, .06f, c);
                        m.Box(0, -.51f, .32f, .05f, .05f, .19f, c);
                        m.Box(0, -.47f, .22f, .05f, .09f, .05f, c);
                    }
                    else if (job == Job.Mason)
                    {
                        m.Box(0, -.36f, .34f, .08f, .41f, .065f, iron);
                        for (int i = -1; i <= 1; i += 2)
                            m.Box(0, -.4f + i * .21f, .29f, .055f, .08f, .09f, iron);
                    }
                    else m.Box(0, -.53f, .31f, .105f, job == Job.Builder ? .29f : .2f, job == Job.Builder ? .12f : .2f, iron);
                    break;
                case Part.Bundle:
                case Part.Logs:
                case Part.Ore:
                    for (int i = -1; i <= 1; i++)
                        m.Box(0, i == 0 ? .08f : -.06f, i * .095f, part == Part.Logs ? .66f : .43f, .15f, .16f,
                            part == Part.Bundle ? 0xf3c559 : part == Part.Logs ? handle : 0x92979d);
                    m.Box(0, -.075f, 0, .065f, .25f, .366f, hide);
                    break;
                case Part.Fur:
                    m.Box(0, .27f, 0, .54f, .49f, .84f, fur);
                    m.Box(0, .48f, -.48f, .16f, .15f, animal == Species.Fox ? .48f : .18f, fur);
                    break;
                case Part.Hoof:
                    m.Box(0, -.3f, 0, .12f, .3f, .14f, hide);
                    break;
                case Part.Muzzle:
                    m.Box(0, -.07f, .13f, .37f, .37f, .39f, animal == Species.Sheep ? 0x5c4a41 : fur);
                    m.Box(0, -.04f, .34f, .14f, .09f, .075f, 0x38262a);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        m.Box(i * .14f, .13f, .33f, .053f, .055f, .03f, 0x271e21);
                        m.Box(i * .18f, .25f, .12f, .11f, animal == Species.Hare ? .31f : .13f, .11f, fur);
                    }
                    break;
            }
            return m;
        }
    }
}
