using System;

namespace Genesis
{
    public enum Part { Body, Boot, Sleeve, Tool, Bundle, Logs, Ore, Fur, Muzzle, Hoof }

    public static partial class Models
    {
        public static int Look(Person p)
        {
            int style = (int)(Dice.Hash(p.look, p.id, 0) % 12);
            return p.female ? style + 12 : style;
        }

        public static bool IsFemale(int k) => k >= 12;
        public static int Stage(int age) => age < 15 ? 0 : age < 60 ? 1 : 2;
        public static int Locks(int k, int stage) => stage == 2 ? (Idx(k, 2) == 0 ? 0xc2bbb0 : 0xa9a297) : Hair(k);

        // 0=short, 1=bob, 2=thick back braid, 3=bun
        public static int HairStyle(int k, int stage)
        {
            if (!IsFemale(k))
                return stage == 0 ? 0 : (Idx(k, 4) == 3 ? 1 : 0);
            if (stage == 0)
                return Idx(k, 2);
            int m = Idx(k, 3);
            return m == 0 ? 2 : m == 1 ? 3 : 1;
        }

        public static bool HasBeard(int k, int stage) => !IsFemale(k) && (stage == 2 || (stage == 1 && Idx(k, 3) == 0));

        public static bool HasHeadscarf(int k, Job job, int stage) =>
            IsFemale(k) && stage >= 1 && (Idx(k, 3) == 0 || (Idx(k, 4) == 1 && job == Job.Farmer));

        // 0=None, 1=Headscarf, 2=StrawHat, 3=ShepherdHat, 4=CraftCap
        public static int HeadgearKind(int k, Job job, int stage)
        {
            if (HasHeadscarf(k, job, stage))
                return 1;
            if (stage == 0)
                return 0;
            if (job == Job.Farmer)
                return 2;
            if (job == Job.Shepherd)
                return 3;
            if (job == Job.Builder || (job == Job.Mason && Idx(k, 2) == 0))
                return 4;
            return 0;
        }

        public static bool Cap(Job job) => job == Job.Farmer || job == Job.Builder || job == Job.Shepherd;
        public static int Hat(Job job) => job == Job.Farmer ? 0xe4b857 : job == Job.Shepherd ? 0x526458 : 0xc9b99c;
        public static Part? Cargo(Person p) => p.grain > 0 || p.food > 0 ? Part.Bundle : p.wood > 0 ? Part.Logs : p.stone > 0 ? Part.Ore : (Part?)null;

        public static void AnimalLayout(Species species, out float headY, out float headZ,
            out float legX, out float legY, out float legZ, out float scale)
        {
            switch (species)
            {
                case Species.Deer:
                    headY = .80f; headZ = .40f; legX = .135f; legY = .42f; legZ = .31f; scale = 1.04f;
                    return;
                case Species.Boar:
                    headY = .45f; headZ = .38f; legX = .175f; legY = .25f; legZ = .26f; scale = .96f;
                    return;
                case Species.Hare:
                    headY = .45f; headZ = .24f; legX = .125f; legY = .22f; legZ = .19f; scale = .62f;
                    return;
                case Species.Fox:
                    headY = .47f; headZ = .35f; legX = .125f; legY = .28f; legZ = .26f; scale = .86f;
                    return;
                default: // Sheep
                    headY = .54f; headZ = .37f; legX = .155f; legY = .28f; legZ = .25f; scale = .95f;
                    return;
            }
        }

        // Distinct Golden Elder Sunrise Circlet & Chain-of-Office Medallion (rendered via GPU instancing
        // on active settlement Elder W.Mayor041()?.elder — transfers automatically on leadership change!).
        public static Voxels ElderRegalia()
        {
            var m = new Voxels();
            const int gold = 0xdfb14b, goldHi = 0xf7d56a, tealGem = 0x2d7f87, chain = 0xc99636;
            m.mat = Voxels.MatMetal;
            // Stepped Golden Sunrise Circlet perched above hair/headscarf/cap (y = 1.48..1.64).
            m.BoxAO(0, 1.48f, 0, .45f, .055f, .45f, gold, Voxels.FaceAll, 210, 255);
            // Front stepped sunrise crown crest facing +Z!
            m.BoxAO(0, 1.53f, .21f, .30f, .075f, .05f, goldHi, Voxels.FaceAll, 220, 255);
            m.BoxAO(0, 1.60f, .21f, .14f, .075f, .05f, 0xffe284, Voxels.FaceAll, 230, 255);
            m.Box(-.18f, 1.53f, .18f, .06f, .06f, .06f, gold);
            m.Box(.18f, 1.53f, .18f, .06f, .06f, .06f, gold);
            // Turquoise valley jewel inset on crown brow!
            m.surface = Voxels.Lantern;
            m.mat = Voxels.MatGlass;
            m.Box(0, 1.545f, .235f, .075f, .065f, .028f, tealGem);
            m.surface = 0;
            // Golden Chain-of-Office draped across shoulders & chest medallion!
            m.mat = Voxels.MatMetal;
            m.Box(0, .86f, 0, .42f, .048f, .30f, chain);
            m.Box(0, .75f, .155f, .14f, .14f, .035f, goldHi);
            m.Box(0, .775f, .172f, .07f, .07f, .022f, tealGem);
            m.Reset();
            return m;
        }

        // Origins are the local joint pivots. Parts are shared via GPU instancing.
        public static Voxels Piece(Part part, int k, Job job, Species animal, int stage)
        {
            var m = new Voxels();
            int coat = Coat(k), skin = Skin(k), hair = Locks(k, stage), shirt = Shirt(k);
            int apron = Apron(k, job);
            bool female = IsFemale(k);
            const int hide = 0x56341e, iron = 0x9fb0b8, handle = 0x9e683b, brass = 0xe1b453;

            switch (part)
            {
                case Part.Body:
                    BuildHumanBody(m, k, job, stage, female, coat, skin, hair, shirt, apron, hide, brass);
                    break;
                case Part.Boot:
                    BuildHumanBoot(m, k, female, hide);
                    break;
                case Part.Sleeve:
                    BuildHumanSleeve(m, k, job, female, coat, shirt, skin);
                    break;
                case Part.Tool:
                    BuildTool(m, job, handle, iron, hide);
                    break;
                case Part.Bundle:
                    BuildWheatSheaf(m, hide);
                    break;
                case Part.Logs:
                    BuildCarriedLogs(m, handle, hide);
                    break;
                case Part.Ore:
                    BuildCarriedStone(m, hide);
                    break;
                case Part.Fur:
                    BuildAnimalBody(m, animal);
                    break;
                case Part.Hoof:
                    BuildAnimalLeg(m, animal, hide);
                    break;
                case Part.Muzzle:
                    BuildAnimalHead(m, animal);
                    break;
            }
            m.Reset();
            return m;
        }

        static void BuildHumanBody(Voxels m, int k, Job job, int stage, bool female,
            int coat, int skin, int hair, int shirt, int apron, int hide, int brass)
        {
            m.mat = Voxels.MatFabric;
            if (female)
            {
                // Layered cream petticoat hem + pleated flared skirt + cream linen blouse + brown laced bodice (05-Villager-Study-Sheet!).
                // Cream petticoat hem peeking neatly below skirt bottom (y = 0.19..0.24).
                m.BoxAO(0, .19f, 0, .47f, .055f, .39f, shirt, Voxels.FaceAll, 175, 240);
                // Flared pleated skirt (y = 0.24..0.52) with subtle vertical pleat ribs & darker lower band.
                m.BoxAO(0, .24f, 0, .45f, .12f, .37f, Voxels.Dye(coat, .84f), Voxels.FaceAll, 182, 242);
                m.BoxAO(0, .36f, 0, .41f, .16f, .32f, coat, Voxels.FaceAll, 196, 248);
                // Cream linen upper blouse with scooped neckline.
                m.BoxAO(0, .52f, 0, .37f, .38f, .25f, shirt, Voxels.FaceAll, 212, 255);
                // Warm brown laced bodice / corset vest over blouse (02-Evening & 05-Villager-Study-Sheet!).
                const int bodice = 0x734a2d;
                m.BoxAO(0, .52f, 0, .39f, .26f, .27f, bodice, Voxels.FaceAll, 200, 250);
                for (int i = -1; i <= 1; i += 2)
                    m.Box(i * .125f, .76f, 0, .075f, .14f, .265f, bodice);
                // Front bodice cream lacing detail.
                m.Box(0, .58f, .14f, .07f, .16f, .018f, shirt);
                if (apron != 0 && job != Job.Farmer)
                    m.Box(0, .26f, .175f, .24f, .24f, .035f, apron);
                // Twin brown leather waist pouches on both hips (05-Villager-Study-Sheet!).
                m.mat = Voxels.MatWood;
                m.Box(-.215f, .42f, .02f, .08f, .115f, .105f, 0x6b4328);
                m.Box(.215f, .42f, .02f, .075f, .105f, .095f, 0x6b4328);
            }
            else
            {
                // Layered linen under-shirt collar + medieval tunic + craftsman vest/apron.
                m.BoxAO(0, .34f, 0, .40f, .56f, .27f, coat, Voxels.FaceAll, 185, 250);
                // Collar & cream shirt V-neck.
                m.Box(0, .82f, 0, .41f, .09f, .29f, shirt);
                m.Box(0, .74f, .135f, .11f, .14f, .025f, shirt);
                // Back shoulder cape / cloak fold for rich silhouette.
                m.Box(0, .44f, -.155f, .41f, .40f, .07f, Voxels.Dye(coat, .78f));
                if (apron != 0)
                {
                    // Craftsman leather/cloth apron + shoulder straps (matching 02-Evening.png miller!).
                    m.Box(0, .30f, .145f, .30f, .44f, .035f, apron);
                    for (int i = -1; i <= 1; i += 2)
                        m.Box(i * .10f, .73f, .142f, .055f, .17f, .028f, apron);
                }
            }

            // Leather belt & brass buckle.
            m.mat = Voxels.MatWood;
            m.Box(0, .50f, 0, .415f, .062f, .295f, hide);
            m.mat = Voxels.MatMetal;
            m.Box(0, .505f, .155f, .086f, .056f, .028f, brass);

            // Neck, shoulder yoke & sculpted voxel head (refined close-up proportions: adult 0.35u, child 0.41u).
            m.mat = Voxels.MatFabric;
            m.BoxAO(0, .84f, 0, .42f, .065f, .265f, female ? shirt : coat, Voxels.FaceAll, 210, 255);
            m.mat = Voxels.MatSkin;
            m.Box(0, .89f, 0, .145f, .085f, .145f, Voxels.Dye(skin, .92f), Voxels.FaceNoBottom);
            float head = stage == 0 ? .41f : .35f;
            float hy = .945f;
            m.BoxAO(0, hy, 0, head, .34f, head, skin, Voxels.FaceAll, 212, 255);
            // Sculpted chin contour, tiny nose bridge & warm ears.
            m.Box(0, hy - .015f, head * .12f, head * .74f, .04f, head * .72f, Voxels.Dye(skin, .94f), Voxels.FaceAll);
            m.Box(0, hy + .11f, head * .5f + .018f, .050f, .060f, .034f, Voxels.Dye(skin, .94f));
            for (int i = -1; i <= 1; i += 2)
                m.Box(i * (head * .5f + .015f), hy + .11f, -.01f, .034f, .075f, .06f, Voxels.Dye(skin, .93f));

            // Expressive dark eyes & subtle brows.
            int eye = EyeColor(k);
            m.mat = Voxels.MatDefault;
            for (int i = -1; i <= 1; i += 2)
            {
                m.Box(i * (head * .24f), hy + .145f, head * .5f + .008f, .052f, .064f, .022f, eye);
                m.Box(i * (head * .24f), hy + .218f, head * .5f + .008f, .064f, .026f, .020f, Voxels.Dye(hair, .85f));
            }
            // Subtle smile / beard for men & elders.
            if (HasBeard(k, stage))
            {
                m.mat = Voxels.MatFabric;
                m.Box(0, hy - .025f, head * .34f, head * .74f, .13f, .16f, hair);
                m.Box(0, hy + .055f, head * .46f, head * .54f, .055f, .065f, Voxels.Dye(hair, 1.06f));
                if (stage == 2)
                    m.Box(0, hy - .085f, head * .38f, head * .46f, .08f, .11f, Voxels.Dye(hair, .94f));
            }
            else
            {
                m.mat = Voxels.MatSkin;
                m.Box(0, hy + .055f, head * .5f + .006f, .08f, .022f, .016f, Voxels.Dye(skin, .80f));
            }

            // Hair crown, bangs, and distinct style geometry.
            int hStyle = HairStyle(k, stage);
            int headgear = HeadgearKind(k, job, stage);
            m.mat = Voxels.MatFabric;

            if (headgear != 1) // Full visible hair crown when not wearing wrapped headscarf
            {
                m.BoxAO(0, hy + .31f, -.01f, head + .055f, .12f, head + .055f, hair, Voxels.FaceAll, 215, 255);
                // Front bangs framing forehead.
                m.Box(0, hy + .25f, head * .5f + .005f, head * .88f, .07f, .048f, Voxels.Dye(hair, 1.06f));
                m.Box(0, hy + .08f, -(head * .5f + .025f), head + .04f, .26f, .10f, hair);
            }
            else
            {
                // Front curly hair bangs peeking neatly under the front edge of the headscarf (02-Evening.png!).
                m.Box(0, hy + .24f, head * .5f + .008f, head * .92f, .085f, .055f, Voxels.Dye(hair, 1.08f));
                for (int i = -1; i <= 1; i += 2)
                    m.Box(i * (head * .48f), hy + .14f, head * .22f, .065f, .15f, .12f, hair);
            }

            // Side hair locks.
            for (int i = -1; i <= 1; i += 2)
            {
                float lockH = hStyle >= 1 ? .25f : .14f;
                float lockY = hStyle >= 1 ? hy + .05f : hy + .16f;
                m.Box(i * (head * .5f + .018f), lockY, -.04f, .058f, lockH, .22f, hair);
            }

            if (hStyle == 2)
            {
                // Iconic thick braided hair hanging down the back (02-Evening.png!).
                m.Box(0, hy + .02f, -(head * .5f + .075f), .135f, .16f, .115f, hair);
                m.Box(.015f, hy - .12f, -(head * .5f + .095f), .125f, .15f, .11f, Voxels.Dye(hair, .92f));
                m.Box(-.01f, hy - .25f, -(head * .5f + .105f), .11f, .14f, .10f, Voxels.Dye(hair, 1.06f));
                m.Box(0, hy - .35f, -(head * .5f + .10f), .085f, .09f, .085f, hair);
                m.mat = Voxels.MatWood;
                m.Box(0, hy - .27f, -(head * .5f + .105f), .12f, .035f, .11f, hide);
                m.mat = Voxels.MatFabric;
            }
            else if (hStyle == 3)
            {
                // Tied chignon bun at back of head.
                m.Box(0, hy + .12f, -(head * .5f + .085f), .18f, .16f, .12f, Voxels.Dye(hair, .95f));
            }

            // Headgear (never clashes with headscarf!).
            switch (headgear)
            {
                case 1: // Tied headscarf / kerchief (02-Evening.png hero teal or cream!).
                {
                    int sc = ScarfColor(k);
                    m.mat = Voxels.MatFabric;
                    m.BoxAO(0, hy + .30f, -.02f, head + .075f, .14f, head + .065f, sc, Voxels.FaceAll, 210, 255);
                    m.Box(0, hy + .27f, head * .34f, head + .06f, .08f, .14f, Voxels.Dye(sc, 1.08f));
                    m.Box(0, hy + .09f, -(head * .5f + .035f), head + .065f, .24f, .11f, Voxels.Dye(sc, .92f));
                    // Folded headscarf knot & two hanging ribbon tails at nape.
                    m.Box(0, hy + .13f, -(head * .5f + .11f), .13f, .10f, .08f, Voxels.Dye(sc, 1.10f));
                    m.Box(-.055f, hy + .01f, -(head * .5f + .13f), .07f, .14f, .05f, Voxels.Dye(sc, .88f));
                    m.Box(.06f, hy + .03f, -(head * .5f + .125f), .065f, .12f, .05f, sc);
                    break;
                }
                case 2: // Farmer wide straw sun hat (01-Morning.png).
                {
                    int straw = Hat(Job.Farmer);
                    m.mat = Voxels.MatStraw;
                    m.BoxAO(0, hy + .33f, 0, .68f, .058f, .68f, straw, Voxels.FaceAll, 200, 255);
                    m.BoxAO(0, hy + .385f, 0, .42f, .135f, .42f, Voxels.Dye(straw, 1.05f), Voxels.FaceNoBottom, 215, 255);
                    m.mat = Voxels.MatFabric;
                    m.Box(0, hy + .39f, 0, .44f, .042f, .44f, hide);
                    break;
                }
                case 3: // Shepherd felt hat (01-Morning.png).
                {
                    int felt = Hat(Job.Shepherd);
                    m.mat = Voxels.MatFabric;
                    m.BoxAO(0, hy + .33f, 0, .56f, .055f, .56f, felt, Voxels.FaceAll, 205, 255);
                    m.BoxAO(0, hy + .385f, 0, .38f, .14f, .40f, Voxels.Dye(felt, 1.08f), Voxels.FaceNoBottom, 215, 255);
                    m.Box(0, hy + .39f, 0, .40f, .04f, .42f, hide);
                    break;
                }
                case 4: // Miller / Craftsman soft cloth cap (02-Evening.png).
                {
                    int cap = Hat(Job.Builder);
                    m.mat = Voxels.MatFabric;
                    m.BoxAO(0, hy + .33f, .01f, .44f, .065f, .46f, cap, Voxels.FaceAll, 215, 255);
                    m.BoxAO(0, hy + .39f, -.01f, .40f, .105f, .40f, Voxels.Dye(cap, 1.06f), Voxels.FaceNoBottom, 220, 255);
                    m.Box(0, hy + .335f, .22f, .36f, .045f, .10f, Voxels.Dye(cap, .86f));
                    break;
                }
            }
        }

        static void BuildHumanBoot(Voxels m, int k, bool female, int hide)
        {
            // Articulated trouser calf + cuffed sturdy leather boot with dark sole.
            m.mat = Voxels.MatFabric;
            int trouser = female ? 0x3b312d : (Idx(k, 2) == 0 ? 0x4b3b34 : 0x3c4348);
            m.BoxAO(0, -.25f, 0, .140f, .25f, .150f, trouser, Voxels.FaceAll, 195, 248);
            m.mat = Voxels.MatWood;
            m.BoxAO(0, -.385f, .024f, .154f, .135f, .220f, hide, Voxels.FaceAll, 180, 240);
            m.Box(0, -.42f, .030f, .162f, .042f, .236f, 0x32221a);
            m.Box(0, -.26f, .008f, .164f, .045f, .170f, Voxels.Dye(hide, 1.15f));
        }

        static void BuildHumanSleeve(Voxels m, int k, Job job, bool female, int coat, int shirt, int skin)
        {
            // Articulated shoulder cap + puffed linen/tunic sleeve + tapered wrist cuff + sculpted hand!
            int sleeveCol = female ? shirt : coat;
            m.mat = Voxels.MatFabric;
            m.BoxAO(0, -.16f, 0, .134f, .20f, .152f, sleeveCol, Voxels.FaceAll, 205, 255);
            m.BoxAO(0, -.29f, 0, .114f, .135f, .130f, Voxels.Dye(sleeveCol, .92f), Voxels.FaceAll, 200, 248);
            m.Box(0, -.315f, 0, .128f, .042f, .144f, female ? coat : Voxels.Dye(coat, .72f));
            m.mat = Voxels.MatSkin;
            m.BoxAO(0, -.405f, .012f, .106f, .098f, .118f, skin, Voxels.FaceAll, 210, 255);
        }

        static void BuildTool(Voxels m, Job job, int handle, int iron, int hide)
        {
            // Gripped cleanly in the hand at local y = -0.36, projecting forward along +Z.
            m.mat = Voxels.MatWood;
            m.flow = Voxels.PackFlow(0, 1);
            switch (job)
            {
                case Job.Farmer:
                    // Curved harvest sickle (01-Morning.png foreground harvester!).
                    m.Box(0, -.36f, .08f, .048f, .052f, .28f, handle);
                    m.flow = 0;
                    m.mat = Voxels.MatMetal;
                    m.Box(0, -.36f, .28f, .036f, .065f, .16f, iron);
                    m.Box(0, -.43f, .38f, .036f, .16f, .065f, Voxels.Dye(iron, 1.08f));
                    m.Box(0, -.52f, .30f, .036f, .055f, .18f, iron);
                    m.Box(0, -.49f, .20f, .036f, .075f, .055f, Voxels.Dye(iron, 1.12f));
                    break;
                case Job.Shepherd:
                    // Tall wooden shepherd's crook (01-Morning.png!).
                    m.Box(0, -.36f, .18f, .050f, .052f, .86f, handle);
                    m.flow = 0;
                    m.Box(0, -.43f, .62f, .050f, .16f, .055f, Voxels.Dye(handle, .90f));
                    m.Box(0, -.50f, .55f, .050f, .052f, .14f, Voxels.Dye(handle, .90f));
                    m.Box(0, -.46f, .48f, .050f, .07f, .05f, handle);
                    break;
                case Job.Mason:
                    // Twin-head mining pickaxe.
                    m.Box(0, -.36f, .14f, .052f, .054f, .58f, handle);
                    m.flow = 0;
                    m.mat = Voxels.MatMetal;
                    m.Box(0, -.36f, .40f, .085f, .44f, .068f, iron);
                    m.Box(0, -.15f, .34f, .058f, .07f, .11f, Voxels.Dye(iron, 1.10f));
                    m.Box(0, -.57f, .34f, .058f, .07f, .11f, Voxels.Dye(iron, 1.10f));
                    break;
                case Job.Woodcutter:
                    // Bearded woodcutter axe.
                    m.Box(0, -.36f, .14f, .052f, .054f, .58f, handle);
                    m.flow = 0;
                    m.mat = Voxels.MatMetal;
                    m.Box(0, -.40f, .39f, .082f, .18f, .14f, iron);
                    m.Box(0, -.54f, .41f, .048f, .18f, .18f, Voxels.Dye(iron, 1.12f));
                    break;
                default: // Builder / Forge hammer
                    m.Box(0, -.36f, .12f, .052f, .054f, .50f, handle);
                    m.flow = 0;
                    m.mat = Voxels.MatMetal;
                    m.Box(0, -.42f, .35f, .12f, .24f, .13f, 0x626c74);
                    m.Box(0, -.36f, .35f, .06f, .08f, .15f, hide);
                    break;
            }
        }

        static void BuildWheatSheaf(Voxels m, int hide)
        {
            // Rich multi-stalk splayed golden wheat sheaf tied at the waist with leather cord (02-Evening.png!).
            const int gold = 0xe8b23a, bright = 0xf7d166, warm = 0xce9228, stem = 0xc58d32;
            m.mat = Voxels.MatStraw;
            // Lower bundled stalks.
            m.BoxAO(-.08f, -.14f, -.03f, .11f, .26f, .11f, stem, Voxels.FaceAll, 200, 245);
            m.BoxAO(.08f, -.15f, .02f, .11f, .27f, .11f, warm, Voxels.FaceAll, 200, 245);
            m.BoxAO(0, -.12f, .05f, .13f, .24f, .12f, gold, Voxels.FaceAll, 205, 250);
            // Mid waist bundle (hands cradle here!).
            m.BoxAO(0, .02f, 0, .28f, .14f, .21f, gold, Voxels.FaceAll, 210, 255);
            // Splayed upper golden wheat heads fanning proudly up and outward.
            m.BoxAO(0, .14f, .01f, .15f, .26f, .14f, bright, Voxels.FaceAll, 220, 255);
            m.BoxAO(-.13f, .13f, -.03f, .13f, .24f, .13f, gold, Voxels.FaceAll, 215, 255);
            m.BoxAO(.13f, .15f, .03f, .13f, .25f, .13f, bright, Voxels.FaceAll, 215, 255);
            m.BoxAO(-.20f, .22f, .04f, .10f, .18f, .10f, warm, Voxels.FaceAll, 220, 255);
            m.BoxAO(.20f, .21f, -.04f, .10f, .19f, .10f, gold, Voxels.FaceAll, 220, 255);
            m.BoxAO(0, .35f, .03f, .11f, .12f, .10f, 0xffe282, Voxels.FaceAll, 230, 255);
            // Tight leather binding cord wrapped around sheaf waist.
            m.mat = Voxels.MatWood;
            m.Box(0, .04f, 0, .31f, .062f, .24f, hide);
        }

        static void BuildCarriedLogs(Voxels m, int handle, int hide)
        {
            m.mat = Voxels.MatBark;
            m.flow = Voxels.PackFlow(1, 0);
            m.BoxAO(0, -.06f, -.085f, .68f, .14f, .14f, 0x7a4e2c, Voxels.FaceAll, 200, 250);
            m.BoxAO(0, -.06f, .085f, .66f, .14f, .14f, 0x8f5d36, Voxels.FaceAll, 200, 250);
            m.BoxAO(0, .075f, 0, .64f, .14f, .14f, handle, Voxels.FaceAll, 215, 255);
            // Pale sawn log ends.
            m.mat = Voxels.MatWood;
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(s * .342f, -.06f, -.085f, .016f, .11f, .11f, 0xd9b37e);
                m.Box(s * .332f, -.06f, .085f, .016f, .11f, .11f, 0xd9b37e);
                m.Box(s * .322f, .075f, 0, .016f, .11f, .11f, 0xe4c28e);
            }
            m.flow = 0;
            m.Box(0, -.07f, 0, .065f, .28f, .33f, hide);
        }

        static void BuildCarriedStone(Voxels m, int hide)
        {
            m.mat = Voxels.MatStone;
            m.BoxAO(-.09f, -.06f, -.04f, .26f, .18f, .22f, 0x8b8781, Voxels.FaceAll, 195, 250);
            m.BoxAO(.11f, -.05f, .05f, .24f, .17f, .20f, 0x9e9890, Voxels.FaceAll, 195, 250);
            m.BoxAO(0, .09f, 0, .26f, .14f, .20f, 0xa8a39b, Voxels.FaceAll, 215, 255);
            m.mat = Voxels.MatWood;
            m.Box(0, -.08f, 0, .065f, .26f, .28f, hide);
        }

        static void BuildAnimalBody(Voxels m, Species animal)
        {
            switch (animal)
            {
                case Species.Sheep:
                    // Fluffy multi-layered cream wool fleece + stubby tail (01-Morning.png flock!).
                    m.mat = Voxels.MatFabric;
                    m.BoxAO(0, .25f, 0, .52f, .46f, .74f, 0xf6ecd7, Voxels.FaceAll, 185, 255);
                    m.BoxAO(0, .30f, .02f, .60f, .34f, .60f, 0xefe2c6, Voxels.FaceAll, 195, 255);
                    m.BoxAO(0, .68f, -.02f, .42f, .10f, .54f, 0xfaf3e4, Voxels.FaceNoBottom, 225, 255);
                    m.Box(0, .42f, -.40f, .16f, .18f, .12f, 0xe8d9bc);
                    break;

                case Species.Deer:
                    // Slender tawny-chestnut body, cream belly, tall graceful neck, white-tipped tail.
                    m.mat = Voxels.MatFabric;
                    m.BoxAO(0, .40f, -.02f, .38f, .36f, .86f, 0xb37345, Voxels.FaceAll, 190, 255);
                    m.Box(0, .36f, -.02f, .32f, .08f, .68f, 0xefe1c7);
                    // Graceful angled neck rising to head pivot (0, 0.80, 0.40).
                    m.BoxAO(0, .56f, .33f, .21f, .34f, .22f, 0xa8693d, Voxels.FaceAll, 205, 255);
                    m.Box(0, .56f, .42f, .14f, .26f, .06f, 0xefe1c7);
                    // Short white-underside deer tail.
                    m.Box(0, .56f, -.48f, .11f, .14f, .12f, 0xf2e7d2);
                    break;

                case Species.Boar:
                    // Heavy bristled dark brown barrel chest with humped ridge mane.
                    m.mat = Voxels.MatFabric;
                    m.BoxAO(0, .23f, 0, .52f, .46f, .82f, 0x563d30, Voxels.FaceAll, 175, 248);
                    m.BoxAO(0, .34f, .12f, .56f, .38f, .46f, 0x4b3529, Voxels.FaceAll, 185, 248);
                    // Dark bristled dorsal crest.
                    m.Box(0, .68f, .06f, .14f, .11f, .64f, 0x36261e);
                    // Curly little tail.
                    m.Box(0, .45f, -.45f, .08f, .12f, .10f, 0x432f25);
                    break;

                case Species.Hare:
                    // Compact rounded sandy-brown body with fluffy white cotton tail.
                    m.mat = Voxels.MatFabric;
                    m.BoxAO(0, .18f, -.02f, .42f, .36f, .54f, 0xa97e58, Voxels.FaceAll, 185, 255);
                    m.Box(0, .20f, .16f, .32f, .24f, .22f, 0xe8dac2);
                    m.Box(0, .26f, -.34f, .19f, .19f, .18f, 0xf6f0e4);
                    break;

                case Species.Fox:
                    // Sleek low-slung russet-orange body, cream chest, long bushy white-tipped tail.
                    m.mat = Voxels.MatFabric;
                    m.BoxAO(0, .26f, 0, .36f, .32f, .76f, 0xd46628, Voxels.FaceAll, 190, 255);
                    m.Box(0, .25f, .28f, .28f, .24f, .22f, 0xf5e8d2);
                    // Bushy tail with iconic white tip.
                    m.BoxAO(0, .32f, -.54f, .20f, .18f, .38f, 0xd46628, Voxels.FaceAll, 195, 252);
                    m.BoxAO(0, .34f, -.80f, .18f, .16f, .20f, 0xf7f1e6, Voxels.FaceAll, 215, 255);
                    break;
            }
        }

        static void BuildAnimalLeg(Voxels m, Species animal, int hide)
        {
            m.mat = Voxels.MatFabric;
            switch (animal)
            {
                case Species.Deer:
                    m.BoxAO(0, -.32f, 0, .095f, .32f, .105f, 0xb37345, Voxels.FaceAll, 195, 245);
                    m.BoxAO(0, -.42f, 0, .10f, .11f, .115f, 0x3b2c25, Voxels.FaceAll, 175, 225);
                    break;
                case Species.Boar:
                    m.BoxAO(0, -.25f, 0, .125f, .25f, .135f, 0x453127, Voxels.FaceAll, 175, 235);
                    break;
                case Species.Hare:
                    m.BoxAO(0, -.22f, .02f, .11f, .22f, .16f, 0x9c724e, Voxels.FaceAll, 185, 245);
                    break;
                case Species.Fox:
                    m.BoxAO(0, -.16f, 0, .095f, .16f, .10f, 0xd46628, Voxels.FaceAll, 200, 248);
                    m.BoxAO(0, -.28f, .01f, .098f, .13f, .115f, 0x302322, Voxels.FaceAll, 175, 225);
                    break;
                default: // Sheep
                    m.BoxAO(0, -.28f, 0, .105f, .28f, .115f, 0x483830, Voxels.FaceAll, 175, 235);
                    break;
            }
        }

        static void BuildAnimalHead(Voxels m, Species animal)
        {
            const int eye = 0x221b1e, nose = 0x322326;
            m.mat = Voxels.MatFabric;
            switch (animal)
            {
                case Species.Sheep:
                    m.BoxAO(0, -.08f, .12f, .32f, .30f, .34f, 0x52423a, Voxels.FaceAll, 195, 250);
                    // Fluffy cream wool forelock cap on sheep's forehead.
                    m.Box(0, .19f, .08f, .30f, .11f, .24f, 0xf6ecd7);
                    m.Box(0, -.04f, .30f, .13f, .08f, .06f, nose);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        m.Box(i * .13f, .09f, .29f, .048f, .052f, .025f, eye);
                        // Drooping woolly ears.
                        m.Box(i * .20f, .06f, .08f, .10f, .15f, .09f, 0x5e4c43);
                    }
                    break;

                case Species.Deer:
                    m.BoxAO(0, -.06f, .12f, .24f, .24f, .32f, 0xb37345, Voxels.FaceAll, 200, 255);
                    m.Box(0, -.05f, .30f, .15f, .13f, .14f, 0xa2663c);
                    m.Box(0, -.01f, .38f, .085f, .065f, .045f, nose);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        m.Box(i * .11f, .07f, .26f, .042f, .048f, .024f, eye);
                        m.Box(i * .15f, .16f, .04f, .08f, .16f, .07f, 0x9e623a);
                        // Branching voxel antlers!
                        m.mat = Voxels.MatWood;
                        m.Box(i * .10f, .18f, .09f, .045f, .22f, .045f, 0x73563d);
                        m.Box(i * .18f, .30f, .09f, .16f, .045f, .045f, 0x73563d);
                        m.Box(i * .24f, .32f, .09f, .045f, .16f, .045f, 0x826348);
                        m.Box(i * .14f, .27f, .16f, .04f, .12f, .04f, 0x826348);
                        m.mat = Voxels.MatFabric;
                    }
                    break;

                case Species.Boar:
                    m.BoxAO(0, -.08f, .14f, .38f, .34f, .38f, 0x563d30, Voxels.FaceAll, 185, 248);
                    // Broad flat boar snout disk.
                    m.Box(0, -.06f, .36f, .22f, .15f, .10f, 0x8f6b5f);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        m.Box(i * .15f, .11f, .32f, .048f, .048f, .025f, eye);
                        m.Box(i * .18f, .24f, .08f, .09f, .12f, .09f, 0x432f25);
                        // Curved ivory boar tusks!
                        m.mat = Voxels.MatPlaster;
                        m.Box(i * .14f, -.04f, .36f, .045f, .14f, .045f, 0xf2e7d0);
                        m.mat = Voxels.MatFabric;
                    }
                    break;

                case Species.Hare:
                    m.BoxAO(0, -.06f, .10f, .30f, .28f, .30f, 0xa97e58, Voxels.FaceAll, 195, 255);
                    m.Box(0, -.03f, .26f, .09f, .06f, .04f, 0xc78981);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        m.Box(i * .12f, .08f, .24f, .048f, .054f, .024f, eye);
                        // Tall upright hare ears!
                        m.Box(i * .10f, .20f, .05f, .085f, .38f, .085f, 0xa97e58);
                        m.Box(i * .10f, .24f, .09f, .045f, .26f, .025f, 0xd8a898);
                    }
                    break;

                case Species.Fox:
                    m.BoxAO(0, -.06f, .12f, .30f, .26f, .30f, 0xd46628, Voxels.FaceAll, 200, 255);
                    // White cheek fur & pointed fox muzzle.
                    m.Box(0, -.06f, .17f, .32f, .11f, .18f, 0xf5e8d2);
                    m.Box(0, -.04f, .32f, .15f, .12f, .18f, 0xd46628);
                    m.Box(0, -.01f, .42f, .075f, .06f, .05f, nose);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        m.Box(i * .11f, .07f, .27f, .048f, .048f, .024f, eye);
                        // Pointed fox ears with dark tips.
                        m.Box(i * .12f, .19f, .08f, .09f, .15f, .075f, 0xd46628);
                        m.Box(i * .12f, .32f, .08f, .075f, .07f, .065f, 0x332524);
                    }
                    break;
            }
        }
    }
}
