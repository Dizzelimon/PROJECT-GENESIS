using System;
using System.Collections.Generic;
using UnityEngine;

namespace Genesis
{
    // Procedural 48x48 voxel-shaded villager portrait generator synced 1-to-1 with
    // Assets/Core/Models.cs & Assets/Core/Geometry/Figures.cs appearance rules:
    // Look, IsFemale, Stage, Skin, Locks, Coat, Shirt, Apron, EyeColor,
    // HairStyle (short/bob/braid/bun), HasBeard, HeadgearKind (headscarf/straw/shepherd/cap), ScarfColor, Hat.
    public static class Art03Portraits
    {
        const int Size = 48;

        struct PortraitKey : IEquatable<PortraitKey>
        {
            public int look;
            public Job job;
            public int stage;
            public bool dead;

            public bool Equals(PortraitKey o) => look == o.look && job == o.job && stage == o.stage && dead == o.dead;
            public override bool Equals(object obj) => obj is PortraitKey o && Equals(o);
            public override int GetHashCode() => unchecked(((look * 397 ^ (int)job) * 397 ^ stage) * 2 ^ (dead ? 1 : 0));
        }

        static readonly Dictionary<PortraitKey, Texture2D> cache = new Dictionary<PortraitKey, Texture2D>();

        public static Texture2D Get(Person p, int age) =>
            Get(Models.Look(p), p.job, Models.Stage(age), p.dead);

        public static Texture2D Get(int look, Job job, int stage, bool dead = false)
        {
            var key = new PortraitKey { look = look, job = job, stage = stage, dead = dead };
            if (cache.TryGetValue(key, out var existing) && existing)
                return existing;

            var tex = BuildPortraitTexture(look, job, stage, dead);
            cache[key] = tex;
            return tex;
        }

        public static void DrawPortrait(Rect rect, Person p, int age, bool highlight = false, bool isElder = false)
        {
            if (Event.current.type != EventType.Repaint || p == null) return;
            DrawFramedPortrait(rect, Get(p, age), highlight || isElder, false, isElder);
        }

        public static void DrawMiniPortrait(Rect rect, Person p, int age, bool hover = false, bool isElder = false)
        {
            if (Event.current.type != EventType.Repaint || p == null) return;
            DrawFramedPortrait(rect, Get(p, age), hover || isElder, true, isElder);
        }

        static void DrawFramedPortrait(Rect rect, Texture2D tex, bool highlight, bool mini = false, bool isElder = false)
        {
            if (!tex) return;
            Art03Chrome.DrawSolid(rect, Art03Chrome.Trough);
            var inner = new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, rect.height - 4f);
            GUI.DrawTexture(inner, tex, ScaleMode.ScaleToFit, false);

            Color border = isElder ? Art03Chrome.BrassBright : highlight ? Art03Chrome.BrassBright : Art03Chrome.Brass;
            Art03Chrome.DrawBorder(rect, isElder ? 2.2f : mini ? 1.2f : 1.8f, border);
            if (!mini)
            {
                Art03Chrome.DrawBorder(new Rect(rect.x + 3f, rect.y + 3f, rect.width - 6f, rect.height - 6f), 1f,
                    isElder ? Art03Chrome.Brass : Art03Chrome.BrassHair);
                // Crisp stepped corner dots matching 02-Evening.png portrait bezel
                Color hi = Art03Chrome.BrassBright;
                Art03Chrome.DrawSolid(new Rect(rect.x, rect.y, 4f, 2f), hi);
                Art03Chrome.DrawSolid(new Rect(rect.x, rect.y, 2f, 4f), hi);
                Art03Chrome.DrawSolid(new Rect(rect.xMax - 4f, rect.y, 4f, 2f), hi);
                Art03Chrome.DrawSolid(new Rect(rect.xMax - 2f, rect.y, 2f, 4f), hi);
                Art03Chrome.DrawSolid(new Rect(rect.x, rect.yMax - 2f, 4f, 2f), hi);
                Art03Chrome.DrawSolid(new Rect(rect.x, rect.yMax - 4f, 2f, 4f), hi);
                Art03Chrome.DrawSolid(new Rect(rect.xMax - 4f, rect.yMax - 2f, 4f, 2f), hi);
                Art03Chrome.DrawSolid(new Rect(rect.xMax - 2f, rect.yMax - 4f, 2f, 4f), hi);
            }
            if (isElder)
            {
                float badge = mini ? 15f : 20f;
                var br = new Rect(rect.xMax - badge - 1f, rect.y + 1f, badge, badge);
                Art03Chrome.DrawSolid(br, new Color(0.05f, 0.14f, 0.17f, 0.94f));
                Art03Chrome.DrawBorder(br, 1f, Art03Chrome.BrassBright);
                Art03Chrome.DrawIcon(new Rect(br.x + 2f, br.y + 2f, badge - 4f, badge - 4f), Art03Icon.Crown);
            }
        }

        // Showcase-only helper rendering 6 diverse villagers (matching 3D Figures.cs variations).
        public static void DrawPortraitShowcasePreview(Rect rect)
        {
            Art03Chrome.DrawFramedPanel(rect, true, true, 0.96f);
            float pad = 12f;
            Art03Branding.DrawDisplayText(
                new Rect(rect.x + pad, rect.y + 8f, rect.width - pad * 2f, 26f),
                "ВОКСЕЛЬНЫЕ ПОРТРЕТЫ • СИНХРОННО С 3D-МОДЕЛЬЮ",
                Art03Chrome.BrassBright, TextAnchor.MiddleCenter, 1.0f, 0.56f, true);
            Art03Chrome.DrawDivider(rect.x + pad, rect.y + 36f, rect.width - pad * 2f);

            var presets = new[]
            {
                (12, Job.Farmer, 1, false, "Земледелица"),
                (0, Job.Builder, 2, false, "Старейшина"),
                (18, Job.Farmer, 0, false, "Ребёнок"),
                (3, Job.Shepherd, 1, false, "Пастух"),
                (14, Job.Mason, 1, false, "Каменотёс"),
                (6, Job.Woodcutter, 1, false, "Лесоруб")
            };

            int cols = 3;
            float cellW = (rect.width - pad * 2f - 16f) / cols;
            float cellH = (rect.height - 54f - pad) / 2f;
            float sz = Mathf.Min(cellW - 12f, cellH - 24f);

            var st = new GUIStyle(GUI.skin.label) { fontSize = 11, alignment = TextAnchor.MiddleCenter };
            st.normal.textColor = Color.white;

            for (int i = 0; i < presets.Length; i++)
            {
                int col = i % cols;
                int row = i / cols;
                float cx = rect.x + pad + col * (cellW + 8f);
                float cy = rect.y + 44f + row * cellH;
                var pr = new Rect(cx + (cellW - sz) * 0.5f, cy, sz, sz);
                DrawFramedPortrait(pr, Get(presets[i].Item1, presets[i].Item2, presets[i].Item3, presets[i].Item4), i == 0);
                Art03Chrome.DrawTextShadow(new Rect(cx, pr.yMax + 2f, cellW, 18f), presets[i].Item5, st, Art03Chrome.Cream);
            }
        }

        // -------------------------------------------------------------------
        // 48x48 Voxel Bust Renderer
        // -------------------------------------------------------------------

        static Color32 FromRgb(int rgb, float shade = 1f)
        {
            float r = ((rgb >> 16) & 255) * shade;
            float g = ((rgb >> 8) & 255) * shade;
            float b = (rgb & 255) * shade;
            return new Color32(
                (byte)Mathf.Clamp(Mathf.RoundToInt(r), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(g), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(b), 0, 255),
                255);
        }

        static Color32 TintWarm(int rgb, float shade)
        {
            float r = ((rgb >> 16) & 255) * (shade * 1.04f);
            float g = ((rgb >> 8) & 255) * (shade * 1.00f);
            float b = (rgb & 255) * (shade * 0.94f);
            return new Color32(
                (byte)Mathf.Clamp(Mathf.RoundToInt(r), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(g), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(b), 0, 255),
                255);
        }

        static Color32 TintCool(int rgb, float shade)
        {
            float r = ((rgb >> 16) & 255) * (shade * 0.92f);
            float g = ((rgb >> 8) & 255) * (shade * 0.97f);
            float b = (rgb & 255) * (shade * 1.07f);
            return new Color32(
                (byte)Mathf.Clamp(Mathf.RoundToInt(r), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(g), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(b), 0, 255),
                255);
        }

        static Texture2D BuildPortraitTexture(int k, Job job, int stage, bool dead)
        {
            var buf = new Color32[Size * Size];
            var fg = new bool[Size * Size];

            bool female = Models.IsFemale(k);
            int skinRgb = Models.Skin(k);
            int hairRgb = Models.Locks(k, stage);
            int coatRgb = Models.Coat(k);
            int shirtRgb = Models.Shirt(k);
            int apronRgb = Models.Apron(k, job);
            int eyeRgb = Models.EyeColor(k);
            int hairStyle = Models.HairStyle(k, stage);
            bool hasBeard = Models.HasBeard(k, stage);
            int headgear = Models.HeadgearKind(k, job, stage);
            int scarfRgb = Models.ScarfColor(k);
            int hatRgb = Models.Hat(job);
            const int hideRgb = 0x56341E;
            const int brassRgb = 0xE1B453;

            // 1. Deep blue-teal studio backdrop with gentle warm radial halo behind bust
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float dx = (x - 24f) / 24f;
                    float dy = (y - 23f) / 24f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float glow = Mathf.Clamp01(1f - dist * 0.92f);
                    float r = Mathf.Lerp(10f, 27f, glow);
                    float g = Mathf.Lerp(26f, 56f, glow);
                    float b = Mathf.Lerp(32f, 64f, glow);
                    buf[y * Size + x] = new Color32((byte)r, (byte)g, (byte)b, 255);
                }
            }

            // Coordinate system: y=0 TOP, y=47 BOTTOM (flipped on upload)
            void Plot(int x, int y, Color32 c, bool markFg = true)
            {
                if (x < 0 || x >= Size || y < 0 || y >= Size) return;
                buf[y * Size + x] = c;
                if (markFg) fg[y * Size + x] = true;
            }

            void VoxelBox(int x0, int y0, int w, int h, int rgb, float keyLight = 1.0f)
            {
                // Voxel-beveled shading: warm key light from top-left, cool shadow on bottom-right!
                for (int y = y0; y < y0 + h; y++)
                {
                    for (int x = x0; x < x0 + w; x++)
                    {
                        float shade = keyLight;
                        if (y == y0) shade *= 1.12f;
                        else if (y == y0 + h - 1) shade *= 0.84f;
                        if (x == x0) shade *= 1.06f;
                        else if (x >= x0 + w - 2) shade *= 0.86f;
                        Color32 col = shade >= 1.0f ? TintWarm(rgb, shade) : TintCool(rgb, shade);
                        Plot(x, y, col);
                    }
                }
            }

            // Slight 3/4 head/bust offset (looking right-front like 02-Evening.png!)
            int headShiftY = stage == 0 ? 3 : 0; // Children sit slightly lower in frame
            int headW = stage == 0 ? 18 : 17;
            int headH = stage == 0 ? 18 : 19;
            int headX = 16;
            int headY = 14 + headShiftY;

            // 2. Back hair / bun / headscarf knot tails behind neck & shoulder
            if (headgear == 1)
            {
                // Wrapped headscarf knot & trailing cloth ribbons on back-left (02-Evening.png!)
                VoxelBox(headX - 6, headY + 3, 6, 8, scarfRgb, 0.90f);
                VoxelBox(headX - 8, headY + 9, 4, 6, scarfRgb, 0.84f);
                VoxelBox(headX - 6, headY + 13, 4, 5, scarfRgb, 0.78f);
            }
            else if (hairStyle == 3)
            {
                // Tied hair bun behind left-back of head
                VoxelBox(headX - 5, headY + 4, 6, 7, hairRgb, 0.90f);
                VoxelBox(headX - 4, headY + 5, 4, 5, hairRgb, 1.04f);
            }
            else if (hairStyle == 1)
            {
                // Fuller bob back hair behind neck
                VoxelBox(headX - 3, headY + 7, 5, 13, hairRgb, 0.86f);
                VoxelBox(headX + headW - 2, headY + 7, 3, 12, hairRgb, 0.78f);
            }

            // 3. Shoulders, Tunic/Blouse, Collar, Apron/Vest (y = 33..47)
            int shY = 34 + (stage == 0 ? 2 : 0);
            int shL = stage == 0 ? 11 : 8;
            int shR = stage == 0 ? 38 : 41;
            int shW = shR - shL;

            if (female)
            {
                // Cream linen puffed blouse + bodice vest + apron accents (02-Evening.png!)
                VoxelBox(shL, shY + 2, shW, Size - (shY + 2), shirtRgb, 1.02f);
                VoxelBox(shL + 3, shY, shW - 6, 4, shirtRgb, 1.06f);
                // Structured bodice vest & straps in coat color
                VoxelBox(shL + 6, shY + 5, shW - 12, Size - (shY + 5), coatRgb, 0.96f);
                VoxelBox(shL + 6, shY + 1, 4, 6, coatRgb, 1.02f);
                VoxelBox(shR - 10, shY + 1, 4, 6, coatRgb, 0.92f);
                // Leather shoulder strap / brass clasp detail
                VoxelBox(shL + 11, shY + 9, shW - 22, 2, hideRgb, 0.96f);
                Plot(25, shY + 9, FromRgb(brassRgb, 1.1f));
                Plot(26, shY + 9, FromRgb(brassRgb, 1.0f));
                if (apronRgb != 0)
                    VoxelBox(shL + 10, shY + 11, shW - 20, Size - (shY + 11), apronRgb, 0.98f);
            }
            else
            {
                // Male tunic coat + cream shirt V-collar + optional craftsman apron & straps!
                VoxelBox(shL, shY + 2, shW, Size - (shY + 2), coatRgb, 0.98f);
                VoxelBox(shL + 3, shY, shW - 6, 4, coatRgb, 1.04f);
                // Cream shirt collar & open V-neck
                VoxelBox(18, shY - 1, 13, 4, shirtRgb, 1.06f);
                VoxelBox(21, shY + 3, 7, 5, shirtRgb, 0.96f);
                VoxelBox(23, shY + 8, 3, 3, shirtRgb, 0.88f);
                if (apronRgb != 0)
                {
                    // Craftsman apron & shoulder straps matching 02-Evening.png miller!
                    VoxelBox(14, shY + 6, 20, Size - (shY + 6), apronRgb, 0.96f);
                    VoxelBox(15, shY + 1, 3, 7, apronRgb, 1.02f);
                    VoxelBox(30, shY + 1, 3, 7, apronRgb, 0.90f);
                }
                // Brass collar brooch / toggle
                Plot(24, shY + 8, FromRgb(brassRgb, 1.12f));
            }

            // 4. Neck & chin cast shadow
            VoxelBox(21, headY + headH - 2, 7, 6, skinRgb, 0.88f);
            VoxelBox(21, headY + headH - 1, 7, 2, skinRgb, 0.72f); // crisp shadow directly under chin

            // 5. Sculpted Voxel Head (slightly turned 3/4 to the right, matching 02-Evening & 05-People-Portraits!)
            VoxelBox(headX, headY, headW, headH - 2, skinRgb, 1.02f);
            VoxelBox(headX + 1, headY + headH - 2, headW - 2, 2, skinRgb, 0.94f); // sculpted tapered jawline!
            // Warm left-side ear peeking cleanly
            VoxelBox(headX - 2, headY + 7, 2, 5, skinRgb, 0.92f);
            // Subtle voxel cheek warmth & sunlit temple highlight
            Plot(headX + 4, headY + 11, TintWarm(skinRgb, 0.95f));
            Plot(headX + 5, headY + 11, TintWarm(skinRgb, 0.95f));
            Plot(headX + headW - 3, headY + 11, TintWarm(skinRgb, 0.92f));
            // Sculpted nose bridge (shifted +1 right for 3/4 turn!)
            int noseX = headX + headW / 2 + 1;
            Plot(noseX, headY + 8, TintWarm(skinRgb, 1.10f));
            Plot(noseX, headY + 9, TintWarm(skinRgb, 1.12f));
            Plot(noseX, headY + 10, TintWarm(skinRgb, 1.06f));
            Plot(noseX + 1, headY + 10, TintCool(skinRgb, 0.86f));
            Plot(noseX, headY + 11, TintCool(skinRgb, 0.82f));

            // 6. Expressive Eyes (with warm ivory sclera + dark voxel pupil matching 02-Evening & 05-Villager-Study!) & Eyebrows
            int eyeY = headY + 7;
            int leftEyeX = headX + 5;
            int rightEyeX = headX + headW - 5;
            Color32 eyeCol = FromRgb(eyeRgb, 1.0f);
            Color32 sclera = new Color32(246, 238, 224, 255);
            Color32 eyeGlint = new Color32(255, 250, 238, 255);
            Color32 browCol = FromRgb(hairRgb, 0.82f);

            // Left eye: warm ivory outer sclera + crisp dark 2x3 iris looking slightly right (3/4 turn!)
            Plot(leftEyeX - 1, eyeY, sclera);
            Plot(leftEyeX - 1, eyeY + 1, sclera);
            Plot(leftEyeX - 1, eyeY + 2, sclera);
            Plot(leftEyeX, eyeY, eyeCol);
            Plot(leftEyeX + 1, eyeY, eyeCol);
            Plot(leftEyeX, eyeY + 1, eyeCol);
            Plot(leftEyeX + 1, eyeY + 1, eyeCol);
            Plot(leftEyeX, eyeY + 2, eyeCol);
            Plot(leftEyeX + 1, eyeY + 2, eyeCol);
            Plot(leftEyeX, eyeY, eyeGlint);

            // Right eye
            Plot(rightEyeX - 1, eyeY, sclera);
            Plot(rightEyeX - 1, eyeY + 1, sclera);
            Plot(rightEyeX - 1, eyeY + 2, sclera);
            Plot(rightEyeX, eyeY, eyeCol);
            Plot(rightEyeX + 1, eyeY, eyeCol);
            Plot(rightEyeX, eyeY + 1, eyeCol);
            Plot(rightEyeX + 1, eyeY + 1, eyeCol);
            Plot(rightEyeX, eyeY + 2, eyeCol);
            Plot(rightEyeX + 1, eyeY + 2, eyeCol);
            Plot(rightEyeX, eyeY, eyeGlint);

            // Eyebrows (bushier for elders!)
            int browH = stage == 2 ? 2 : 1;
            for (int by = 0; by < browH; by++)
            {
                for (int dx = -1; dx <= 2; dx++) Plot(leftEyeX + dx, eyeY - 2 - by, browCol);
                for (int dx = -1; dx <= 2; dx++) Plot(rightEyeX + dx, eyeY - 2 - by, browCol);
            }

            // Elder laugh/age lines beside eyes & brow
            if (stage == 2)
            {
                Plot(leftEyeX - 2, eyeY + 1, TintCool(skinRgb, 0.84f));
                Plot(leftEyeX + 1, eyeY + 4, TintCool(skinRgb, 0.88f));
                Plot(rightEyeX, eyeY + 4, TintCool(skinRgb, 0.88f));
            }

            // 7. Beard or Gentle Smile
            if (hasBeard)
            {
                // Full sculpted mustache & beard matching 02-Evening.png elder/miller!
                VoxelBox(headX + 1, headY + 13, headW - 2, 7, hairRgb, 0.96f);
                VoxelBox(headX + 3, headY + 12, headW - 5, 3, hairRgb, 1.06f); // mustache
                // Dark lip accent nestled in mustache
                Plot(noseX - 1, headY + 14, TintCool(hairRgb, 0.62f));
                Plot(noseX, headY + 14, TintCool(hairRgb, 0.62f));
                Plot(noseX + 1, headY + 14, TintCool(hairRgb, 0.62f));
                if (stage == 2)
                    VoxelBox(headX + 4, headY + 19, headW - 8, 4, hairRgb, 0.90f); // elder fuller beard tip
            }
            else
            {
                // Warm gentle voxel smile
                Color32 mouth = TintWarm(skinRgb, 0.72f);
                Plot(noseX - 2, headY + 13, mouth);
                Plot(noseX - 1, headY + 14, mouth);
                Plot(noseX, headY + 14, mouth);
                Plot(noseX + 1, headY + 14, mouth);
                Plot(noseX + 2, headY + 13, mouth);
            }

            // 8. Hair Crown, Side Locks & Iconic Thick Shoulder Braid!
            if (headgear != 1)
            {
                // Stepped rounded voxel hair crown + layered bangs (organic dome, never flat square!)
                VoxelBox(headX - 2, headY - 3, headW + 4, 6, hairRgb, 1.04f);
                VoxelBox(headX, headY - 5, headW, 3, hairRgb, 1.10f);
                VoxelBox(headX + 2, headY - 6, headW - 4, 2, hairRgb, 1.14f);
                // Side locks framing temples/cheeks
                int sideH = hairStyle >= 1 ? 15 : 8;
                VoxelBox(headX - 2, headY + 2, 4, sideH, hairRgb, 0.98f);
                VoxelBox(headX + headW - 1, headY + 2, 3, hairStyle >= 1 ? 12 : 6, hairRgb, 0.86f);
                // Natural stepped front bangs
                VoxelBox(headX + 1, headY + 1, 7, 3, hairRgb, 1.08f);
                VoxelBox(headX + 8, headY + 1, 5, 2, hairRgb, 1.02f);
                VoxelBox(headX + 13, headY + 1, 4, 3, hairRgb, 0.96f);
            }
            else
            {
                // Headscarf mode: rich curled front bangs & cheek wisps peeking cleanly under scarf edge!
                VoxelBox(headX - 1, headY + 1, 5, 10, hairRgb, 1.04f);
                VoxelBox(headX + 2, headY + 1, 8, 4, hairRgb, 1.10f);
                VoxelBox(headX + 10, headY + 1, 6, 3, hairRgb, 1.02f);
                VoxelBox(headX + headW - 2, headY + 2, 3, 6, hairRgb, 0.90f);
            }

            if (hairStyle == 2)
            {
                // Iconic thick braided hair draping proudly over left shoulder (02-Evening & 05-Villager-Study!)
                int bx = headX - 3;
                int by = headY + 11;
                VoxelBox(bx, by, 6, 5, hairRgb, 1.08f);
                VoxelBox(bx + 2, by + 1, 3, 2, hairRgb, 1.18f);
                VoxelBox(bx - 1, by + 5, 6, 5, hairRgb, 0.92f);
                VoxelBox(bx, by + 6, 3, 2, hairRgb, 1.12f);
                VoxelBox(bx, by + 10, 6, 5, hairRgb, 1.08f);
                VoxelBox(bx + 2, by + 11, 3, 2, hairRgb, 1.16f);
                VoxelBox(bx - 1, by + 15, 6, 5, hairRgb, 0.94f);
                VoxelBox(bx, by + 19, 5, 4, hairRgb, 1.04f);
                // Leather braid tie band
                VoxelBox(bx - 1, by + 18, 6, 2, hideRgb, 1.02f);
            }

            // 9. Headgear (100% synced with Models.HeadgearKind: never clashes!)
            switch (headgear)
            {
                case 1: // Tied Headscarf / Kerchief with rounded stepped voxel crown (02-Evening & 05-People-Portraits!)
                {
                    VoxelBox(headX - 3, headY - 4, headW + 5, 6, scarfRgb, 1.03f);
                    VoxelBox(headX - 1, headY - 6, headW + 1, 3, scarfRgb, 1.10f);
                    VoxelBox(headX + 2, headY - 7, headW - 5, 2, scarfRgb, 1.16f);
                    // Side drape framing temple & ear
                    VoxelBox(headX - 4, headY + 1, 4, 8, scarfRgb, 0.92f);
                    // Woven fold highlight across crown
                    VoxelBox(headX + 1, headY - 3, headW - 3, 2, scarfRgb, 1.18f);
                    break;
                }
                case 2: // Farmer wide straw sun hat with rounded stepped dome
                {
                    // Shadow cast across upper forehead
                    VoxelBox(headX, headY + 1, headW, 2, skinRgb, 0.78f);
                    // Wide curved voxel straw brim
                    VoxelBox(headX - 9, headY - 3, headW + 18, 4, hatRgb, 1.04f);
                    VoxelBox(headX - 6, headY - 4, headW + 12, 2, hatRgb, 1.10f);
                    // Tapered stepped straw crown + leather band
                    VoxelBox(headX - 1, headY - 9, headW + 2, 6, hatRgb, 1.06f);
                    VoxelBox(headX + 1, headY - 11, headW - 2, 3, hatRgb, 1.12f);
                    VoxelBox(headX - 1, headY - 5, headW + 2, 2, hideRgb, 1.02f);
                    break;
                }
                case 3: // Shepherd felt brimmed hat with stepped dome
                {
                    VoxelBox(headX - 6, headY - 3, headW + 12, 4, hatRgb, 1.02f);
                    VoxelBox(headX, headY - 9, headW, 6, hatRgb, 1.06f);
                    VoxelBox(headX + 2, headY - 11, headW - 4, 3, hatRgb, 1.12f);
                    VoxelBox(headX, headY - 5, headW, 2, hideRgb, 1.0f);
                    break;
                }
                case 4: // Craftsman / Miller puffy cloth cap (02-Evening & 05-People-Portraits!)
                {
                    VoxelBox(headX - 2, headY - 3, headW + 6, 4, hatRgb, 0.96f);
                    VoxelBox(headX - 2, headY - 7, headW + 4, 5, hatRgb, 1.06f);
                    VoxelBox(headX + 1, headY - 9, headW - 2, 3, hatRgb, 1.12f);
                    // Cap bill / peak on right side
                    VoxelBox(headX + headW - 2, headY - 2, 7, 3, hatRgb, 0.86f);
                    break;
                }
            }

            // 10. Crisp 1-pixel dark-teal voxel silhouette outline around bust so it pops on card!
            var outlineCol = new Color32(8, 22, 27, 255);
            for (int y = 1; y < Size - 1; y++)
            {
                for (int x = 1; x < Size - 1; x++)
                {
                    int idx = y * Size + x;
                    if (fg[idx]) continue;
                    if (fg[idx - 1] || fg[idx + 1] || fg[idx - Size] || fg[idx + Size])
                        buf[idx] = outlineCol;
                }
            }

            // 11. Subtle memorial tint for departed citizens
            if (dead)
            {
                for (int i = 0; i < buf.Length; i++)
                {
                    var c = buf[i];
                    float lum = (c.r * 0.299f + c.g * 0.587f + c.b * 0.114f);
                    buf[i] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(c.r, lum * 0.92f, 0.68f)), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(c.g, lum * 0.95f, 0.68f)), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(c.b, lum * 1.02f, 0.68f)), 0, 255),
                        255);
                }
            }

            // Flip Y into Unity Texture2D space (y=0 bottom)
            var flipped = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                Array.Copy(buf, y * Size, flipped, (Size - 1 - y) * Size, Size);

            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = $"Art03_Portrait_{k}_{job}_{stage}_{(dead ? 1 : 0)}",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels32(flipped);
            tex.Apply(false, true);
            return tex;
        }

        public static void Dispose()
        {
            foreach (var kv in cache)
                if (kv.Value) UnityEngine.Object.Destroy(kv.Value);
            cache.Clear();
        }
    }
}
