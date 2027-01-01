// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;

partial class Loot
{
    sealed record TraderOffer(int Position, int? Copper);
    enum TraderFont { Regular, Compact, Tiny, Scaled }
    sealed record TraderShop(string Vendor, int Rank, TimeSpan? Remaining, TraderOffer[] Offers,
        TraderFont Font=TraderFont.Regular);

    // Input is the current full normalized Buddy frame. Never keep a frame or a prior reading.
    static TraderShop ReadTraderShop(Bitmap frame,int rows=2)
    {
        if (frame == null || frame.Width != 2560 || frame.Height != 1440) return null;
        // The game can redraw text or resample the whole UI at the same screen size.
        // Select the font by the visible caption, name and rank before reading the bag.
        var standard=TraderText.Instance.Read(frame,rows);
        if(standard!=null)return standard;
        if(frame.Tag is Size {Width:3840 or 5120,Height:2160} size &&
            TraderHourglass(frame,TraderProbe.X+ShopShift,TraderProbe.Y)){
            var shifted=TraderText.Instance.Read(frame,rows,scaled:true);
            if(shifted!=null || size.Width==5120)return shifted;
        }
        if(!TraderHourglass(frame,232,272))return null;
        return TraderText.Compact.Value.Read(frame,rows) ?? TraderText.Instance.Read(frame,rows,true)
            ?? (scale is >=.5f and <1f ? TraderText.Instance.Read(frame,rows,scaled:true) : null);
    }

    sealed class TraderPixels(Bitmap bitmap, int priceOffset, TraderFont font=TraderFont.Regular)
    {
        public bool Tiny => font==TraderFont.Tiny;
        public bool NativeUhd => font==TraderFont.Scaled && bitmap.Tag is Size {Width:3840,Height:2160};
        int Rgb(int x, int y) => Pixel(bitmap,x,y);
        public int Red(int x, int y) => (Rgb(x, y) >> 16) & 255;
        // A feature buffer is consumed synchronously, before the next request of that size.
        [ThreadStatic] static Dictionary<int, float[]> scratch;

        public float[] Shape(int x, int y, int width, int height, int floor)
        {
            var buffers = scratch ??= new();
            if (!buffers.TryGetValue(width * height, out var a))
                buffers[width * height] = a = new float[width * height];
            int index = 0;
            for (int j = 0; j < height; j++)
                for (int i = 0; i < width; i++)
                    a[index++] = Math.Max(0, Red(x + i, y + j) - floor);
            float norm = MathF.Sqrt(Similarity(a, a));
            if (norm > 0) for (int i = 0; i < a.Length; i++) a[i] /= norm;
            return a;
        }

        public static float Similarity(float[] a, float[] b)
        {
            int n = System.Numerics.Vector<float>.Count;
            var sum = System.Numerics.Vector<float>.Zero;
            int i = 0;
            for (; i <= a.Length - n; i += n)
                sum += new System.Numerics.Vector<float>(a, i) * new System.Numerics.Vector<float>(b, i);
            float dot = System.Numerics.Vector.Sum(sum);
            for (; i < a.Length; i++) dot += a[i] * b[i];
            return dot;
        }

        public float[] Name => Shape(36, 127, 375, 30, 75);
        public float[] Caption => Shape(77, 273, 188, 30, 70);
        int diamondCenter;
        // Tiny neutral and revered labels can match the same template.
        // Require independent evidence from the numeral and the mask.
        public int CheckTinyFour()
        {
            if (diamondCenter == 0) return 0;
            int left = 13, right = -13, ink = 0, pale = 0, mint = 0;
            for (int y = 143; y <= 151; y++)
                for (int x = -12; x <= 12; x++)
                    if (Red(diamondCenter + x, y) > 126) {
                        left = Math.Min(left, x);
                        right = Math.Max(right, x);
                        ink++;
                    }
            for (int y = 177; y <= 205; y++)
                for (int x = 40; x <= 65; x++) {
                    int rgb = Rgb(diamondCenter + x, y);
                    int r = (rgb >> 16) & 255, g = (rgb >> 8) & 255;
                    if (r > 170 && Math.Abs(g-r) < 25) pale++;
                    if (g > 135 && g-r > 36) mint++;
                }
            int width = right - left + 1;
            if (width is >= 3 and <= 6 && ink is >= 14 and <= 30 &&
                left >= -5 && right <= 4 && pale >= 300 && mint <= 40) return 1;
            if (width is >= 14 and <= 20 && ink is >= 35 and <= 60 &&
                mint >= 350 && pale <= 80) return 4;
            return 0;
        }
        public float[] Rank
        {
            get
            {
                // Centre on the upper tip of the gold diamond. It moves with the header.
                long weighted = 0, sum = 0;
                for (int x = 336; x < 820; x++)
                {
                    int signal = 0;
                    for (int y = 120; y < 128; y++)
                    {
                        int rgb = Rgb(x, y);
                        signal += Math.Max(0, ((rgb >> 16) & 255) - (rgb & 255) - 25);
                    }
                    weighted += x * signal;
                    sum += signal;
                }
                if (sum < 400) return new float[115 * 28];
                int center = diamondCenter = (int)Math.Round((double)weighted / sum);
                return Tiny ? Shape(center + 69, 178, 115, 28, 70) : Shape(center + 71, 182, 115, 28, 70);
            }
        }

        // Position is the centre in half-cell steps. Odd positions belong to wide goods.
        internal static int Center(int position) => 134 + 56 * (position % 20);
        internal static int Baseline(int position) => 459 + 152 * (position / 20);
        internal record struct Group(int Left, int Right, int Scale)
        {
            public int Length => (Right - Left + 5) / 8;
            public int DigitX(int i) => (int)Math.Round((Left + Right) * .5 + 8.2 * (i - (Length - 1) * .5) - 3.5);
        }

        public Group ReadGroup(int left, int right, int y)
        {
            int rg = 0, gb = 0, n = 0;
            for (int x = left; x <= right; x++)
                for (int j = y; j < y + 15; j++)
                {
                    int rgb = Rgb(x, j);
                    int red = (rgb >> 16) & 255, green = (rgb >> 8) & 255;
                    if (red < 121) continue;
                    rg += red - green;
                    gb += green - (rgb & 255);
                    n++;
                }
            // JPEG can reduce both colour differences without changing their
            // ratio. Neutral digits are silver. Gold loses blue, copper loses
            // green as well. Leave weak or intermediate hues unpriced.
            int scale = 0;
            if (n >= 4) {
                if (Math.Abs(rg) <= 8*n && Math.Abs(gb) <= 8*n && Math.Abs(rg+gb) <= 9*n)
                    scale = 100;
                else if (rg+gb >= 12*n && gb >= 5*n) {
                    if (rg >= 4*n && 4*rg >= gb) scale = 1;
                    else if (gb >= 20*n && 6*rg <= gb) scale = 10000;
                }
            }
            var group = new Group(left, right, scale);
            // Both the shop and bag segment at red > 94. A faint tens digit
            // can disappear there. Veto the whole group, including retries.
            if (scale != 0 && !Tiny && group.Length == 1 &&
                TraderText.FaintOne(this, group.DigitX(0) - 8, y)) group.Scale = 0;
            return group;
        }

        public IEnumerable<(int Position, Group[] Groups)> Prices(int rows=2)
        {
            for (int row = 0; row < rows; row++)
            {
                int y = Baseline(20 * row) + priceOffset;
                List<Group> groups = [];
                int left = -1, last = -1;
                for (int x = 80; x <= 1196; x++)
                {
                    int ink = 0;
                    if (x != 1196)
                        for (int j = y; j < y + 15; j++) if (Red(x, j) > 94) ink++;
                    if (ink < 2 && x != 1196) continue;
                    if (left >= 0 && (x - last >= 8 || x == 1196))
                    {
                        groups.Add(ReadGroup(left, last, y));
                        if (x - last > 22 || x == 1196)
                        {
                            double midpoint = (groups[0].Left + last) / 2.0;
                            int step = (int)Math.Round((midpoint - 134) / 56);
                            if (step is >= 0 and <= 18 && Math.Abs(midpoint - Center(step)) <= 8)
                                yield return (row * 20 + step, groups.ToArray());
                            groups.Clear();
                        }
                        left = -1;
                    }
                    if (left < 0) left = x;
                    last = x;
                }
            }
        }
    }

    sealed class TraderText
    {
        internal static readonly TraderText Instance = new(false);
        // HUNGER re-renders text at 90% scale with different glyph spacing.
        internal static readonly Lazy<TraderText> Compact = new(() => new TraderText(true));
        readonly bool compact;
        readonly List<(string Vendor, float[] Shape)> names = [];
        readonly List<(int Rank, float[] Shape)> ranks = [];
        readonly List<(string,Word)> vendorWords = [];
        readonly List<(int,Word)> rankWords = [];
        readonly List<(int Digit, float[] Shape)> digits = [];
        readonly List<(int Digit, float[] Shape)> softDigits = [];
        readonly Dictionary<char, List<float[]>> glyphs = [];
        readonly Dictionary<char, List<float[]>> softened = [];
        readonly float[] caption;
        readonly Word captionWord;

        TraderText(bool compact)
        {
            this.compact = compact;
            // Embedded, Brotli-compressed 8-bit glyph and heading templates.
            using var stream = Resource(compact ? "trader90" : "trader");
            using var input = new BinaryReader(new BrotliStream(stream, CompressionMode.Decompress));
            float[] Template(int length)
            {
                float[] a = new float[length];
                for (int i = 0; i < length; i++) a[i] = input.ReadByte();
                float norm = MathF.Sqrt(TraderPixels.Similarity(a, a));
                if (norm > 0) for (int i = 0; i < length; i++) a[i] /= norm;
                return a;
            }
            caption = Template(188 * 30);
            captionWord=MeasureWord(caption,188,0);
            for (int n = input.ReadInt32(); n > 0; n--)
            {
                string vendor = input.ReadString();
                int rank = input.ReadInt32();
                names.Add((vendor, Template(375 * 30)));
                ranks.Add((rank, Template(115 * 28)));
                vendorWords.Add((vendor, MeasureWord(names[^1].Shape,375,0)));
                rankWords.Add((rank, MeasureWord(ranks[^1].Shape,115,10)));
            }
            for (int n = input.ReadInt32(); n > 0; n--)
            {
                char c = (char)input.ReadByte();
                if (!glyphs.TryGetValue(c, out var variants)) glyphs.Add(c, variants = []);
                variants.Add(Template(13 * 27));
                if (!softened.TryGetValue(c, out var low)) softened.Add(c, low = []);
                low.Add(Soften(variants[^1]));
            }
            for (int n = input.ReadInt32(); n > 0; n--)
                digits.Add((input.ReadByte(), Template(8 * 15)));
            foreach(var (digit,shape) in digits)softDigits.Add((digit,Soften(shape,8)));
        }

        // Fit just the ink, so a change in letter spacing does not accumulate
        // across a long name. The first columns of the rank crop include the mask.
        readonly record struct Word(int Width,float[] Ink);
        static Word MeasureWord(float[] ink,int width,int start)
        {
            int height=ink.Length/width;
            float cut=ink.Max()*.30f;
            if(cut<=0)return default;
            int left=width,right=0,top=height,bottom=0;
            for(int y=0;y<height;y++)
                for(int x=start;x<width;x++){
                    if(ink[y*width+x]<cut)continue;
                    left=Math.Min(left,x);right=Math.Max(right,x);
                    top=Math.Min(top,y);bottom=Math.Max(bottom,y);
                }
            int span=right-left+1;
            if(span<32||bottom-top<6)return default;
            var result=new float[128*16];
            for(int j=0;j<16;j++)
                for(int i=0;i<128;i++){
                    int u=left+(int)((i+.5)*span/128),v=top+(int)((j+.5)*(bottom-top+1)/16);
                    for(int y=Math.Max(0,v-1);y<=Math.Min(height-1,v+1);y++)
                        for(int x=Math.Max(0,u-1);x<=Math.Min(width-1,u+1);x++)
                            result[j*128+i]+=ink[y*width+x];
                }
            float norm=MathF.Sqrt(TraderPixels.Similarity(result,result));
            if(norm==0)return default;
            for(int i=0;i<result.Length;i++)result[i]/=norm;
            return new(span,result);
        }

        static T MatchWord<T>(IEnumerable<(T Label,Word Sample)> bank,Word word) where T:notnull
        {
            if(word.Ink==null)return default;
            var candidates=bank.Where(t=>t.Sample.Ink!=null)
                .Select(t=>(t.Label,t.Sample.Ink));
            var label=Match(candidates,word.Ink,.74f,.10f);
            return bank.Any(t=>EqualityComparer<T>.Default.Equals(t.Label,label)&&
                Math.Abs(t.Sample.Width-word.Width)<=word.Width*.12)?label:default;
        }

        // Sparse caption test before scanning the full heading, timer or price rows.
        bool PossibleShop(Bitmap frame)
        {
            float dot = 0, aa = 0, bb = 0;
            for (int y = 2; y < 30; y += 4)
                for (int x = 1; x < 188; x += 4)
                {
                    float a = caption[188 * y + x];
                    float b = Math.Max(0, ((Pixel(frame, 77 + x, 273 + y) >> 16) & 255) - 70);
                    aa += a * a;
                    bb += b * b;
                    dot += a * b;
                }
            return dot > 0 && dot * dot > .36f * aa * bb;
        }

        internal TraderShop Read(Bitmap bitmap,int rows=2,bool small=false,bool scaled=false)
        {
            if (!small && !scaled && !PossibleShop(bitmap)) return null;
            var font=scaled?TraderFont.Scaled:small?TraderFont.Tiny:compact?TraderFont.Compact:TraderFont.Regular;
            bool large=scaled && scale>1;
            int offset = large ? 1 : small ? -5 : compact ? -1 : 0;
            var frame = new TraderPixels(bitmap, offset, font);
            float similarity = small ? TraderPixels.Similarity(Compact.Value.caption, frame.Shape(81,269,188,30,70))
                                     : TraderPixels.Similarity(caption, frame.Caption);
            if(scaled){
                // Native text can have different advances from a resized screenshot.
                // Require the hourglass, the whole caption, a known name and reputation.
                var word=large?MeasureWord(frame.Shape(77,273,204,30,35),204,0):MeasureWord(frame.Caption,188,0);
                if(word.Ink==null || Math.Abs(word.Width-captionWord.Width)>(large?20:12) ||
                    TraderPixels.Similarity(word.Ink,captionWord.Ink)<.84f)return null;
            }else if (similarity < (small ? .67f : .80f)) return null;
            var heading=large?frame.Shape(36,127,375,30,46):small ? frame.Shape(37,127,375,30,75) : frame.Name;
            var vendor = Match(names, heading, .80f, .08f) ?? MatchWord(vendorWords,MeasureWord(heading,375,0));
            // A clear caption fixes the spacing of the clock and prices. A name
            // missing from this font's samples must not switch the whole layout.
            if(vendor==null && !small && !scaled && similarity>=.90f){
                var other=compact?Instance:Compact.Value;
                vendor=Match(names.Concat(other.names),heading,.80f,.08f) ??
                    MatchWord(vendorWords.Concat(other.vendorWords),MeasureWord(heading,375,0));
            }
            if(vendor==null)return null;
            var reputation=frame.Rank;
            int rank = Match(ranks, reputation, small ? .56f : .74f, small ? .10f : .05f);
            if(rank==0)rank=MatchWord(rankWords,MeasureWord(reputation,115,10));
            if (small && rank is 0 or 4) rank = frame.CheckTinyFour();
            if (rank == 0) return null;
            // At 1080p the compact caption can accompany the scaled clock
            // and lower price line. Keep all normal reads ahead of retries.
            var remaining=ReadTimer(frame,similarity,small,scaled);
            bool compact1080=font==TraderFont.Compact && scale==.75f;
            if(compact1080 && remaining==null)remaining=ReadTimer(frame,similarity,false,true);
            List<TraderOffer> offers = [];
            int occupied = 0;
            foreach (var (position, groups) in frame.Prices(rows))
            {
                // Tooltip text can fall on a price baseline. It must not create a slot.
                int baseline=TraderPixels.Baseline(position)+offset;
                if ((PriceAt(frame,baseline,groups,large)
                    ?? (frame.NativeUhd?PriceAt(frame,baseline-1,groups,uhd:true):null)
                    ?? FallbackPrice(frame,baseline,groups,scaled)
                    ?? Instance.PriceAt(frame,baseline,groups,consensus:true)
                    ?? (compact1080?LowerCompactPrice(frame,baseline+2,groups):null)) is not int copper) continue;
                int mask = (position % 2 == 0 ? 1 : 3) << (position / 2);
                if ((occupied & mask) != 0) return null;
                occupied |= mask;
                offers.Add(new TraderOffer(position, copper));
            }
            return rows>0 && offers.Count == 0 ? null : new TraderShop(vendor, rank, remaining, offers.ToArray(),font);
        }

        int? LowerCompactPrice(TraderPixels frame,int y,TraderPixels.Group[] groups){
            // Two adjacent baselines must agree on every denomination. Require
            // a compact match on at least one, and reject conflicting readings.
            if(FallbackPrice(frame,y,groups,true) is not int price ||
                FallbackPrice(frame,y+1,groups,true)!=price)return null;
            var a=PriceAt(frame,y,groups,true);
            var b=PriceAt(frame,y+1,groups,true);
            if(a!=null && b!=null && a!=b)return null;
            return (a??b)==price?price:null;
        }

        // At 90% the game advances by 12 native pixels per timer character (40/3 normalized).
        int TimerX(int i) => compact ? 274 + (40 * i + 1) / 3 : 271 + 14 * i;
        float[] Cell(TraderPixels s, int i) => s.Shape(TimerX(i), 275, 13, 27, 85);
        bool Gap(TraderPixels s, int i) => !s.Shape(TimerX(i) + 3, 275, 8, 27, 110).Any(x => x > 0);

        static T Match<T>(IEnumerable<(T Label, float[] Shape)> bank, float[] area, float min, float gap)
            where T : notnull
        {
            var ranked = bank.GroupBy(p => p.Label)
                .Select(g => (g.Key, Score: g.Max(p => TraderPixels.Similarity(area, p.Shape))))
                .OrderByDescending(p => p.Score).Take(2).ToArray();
            return ranked.Length == 2 && ranked[0].Score >= min && ranked[0].Score - ranked[1].Score >= gap
                ? ranked[0].Key : default;
        }

        public int? Digit(float[] area,bool soft=false)
        {
            if(soft)area=Soften(area,8);
            Span<float> scores = stackalloc float[10];
            scores.Clear();
            foreach (var (digit, shape) in soft ? softDigits : digits)
                scores[digit] = Math.Max(scores[digit], TraderPixels.Similarity(shape, area));
            int winner = 0;
            for (int i = 1; i < scores.Length; i++) if (scores[i] > scores[winner]) winner = i;
            float top = scores[winner];
            scores[winner] = 0;
            foreach (float other in scores) if (top - other < (soft ? .012f : .003f)) return null;
            return top >= (soft ? .98f : .95f) ? winner : null;
        }

        // Native 720p price digits, four pixels per row, one nibble per intensity.
        static readonly float[][] smallDigits = new[]{
            "2BC37A99986B985B986B986B7A991CC3", "0EA007A007A007A007A007A006A006A0",
            "2CD67A8A897B11A901D308A11C317DDA", "2BC46B99897A119808D5118A998A4CD5",
            "00C605D60AB63AA696A6ADDB11A600A6", "0CDA1C011C103DC312AA008A11A97DB2",
            "05C11A802C116DD58A8A996A7A8A2CD5", "9EEB11A801D304D119A01C602E206C00",
            "2CD47A99898A5B973DD59A8A8A8A3CD5", "2DD47A9A996B8A9A3DE901B404C00B70"
        }.Select(s=>{
            var a=s.Select(c=>(float)"0123456789ABCDEF".IndexOf(c)).ToArray();
            float norm=MathF.Sqrt(TraderPixels.Similarity(a,a));
            return a.Select(v=>v/norm).ToArray();
        }).ToArray();

        static int? SmallDigit(TraderPixels frame, int left, int top)
        {
            Span<float> scores = stackalloc float[10];
            scores.Clear();
            Span<float> a = stackalloc float[32];
            for (int dx = (left-1)&~1; dx <= left+2; dx+=2)
            {
                float sum=0, floor=32;
                for(int k=0;k<32;k++){
                    int x=dx+2*(k%4), y=top+2*(k/4);
                    // Recover the native sample from the two bilinear phases on each axis.
                    float v=Math.Max(0,(9*frame.Red(x,y)-3*frame.Red(x-1,y)-3*frame.Red(x,y-1)+frame.Red(x-1,y-1))*.25f-36);
                    a[k]=v;
                    floor=Math.Min(floor,v);
                }
                // Remove the local black level, including compression around thin strokes.
                for(int k=0;k<a.Length;k++){
                    a[k]-=floor;
                    sum+=a[k]*a[k];
                }
                if(sum<10000)continue;
                float norm=MathF.Sqrt(sum);
                for(int i=0;i<10;i++){
                    float dot=0;
                    for(int k=0;k<32;k++)dot+=a[k]*smallDigits[i][k];
                    scores[i]=Math.Max(scores[i],dot/norm);
                }
            }
            int best=0;
            for(int i=1;i<10;i++)if(scores[i]>scores[best])best=i;
            float topScore=scores[best];
            scores[best]=0;
            foreach(float other in scores)if(topScore-other<.01f)return null;
            return topScore>=.98f?best:null;
        }

        internal static bool FaintOne(TraderPixels frame,int x,int y)
        {
            if (x < 1) return false;
            for (int col = x + 2; col <= x + 6; col++)
            {
                if (frame.Red(col,y+5) is <= 50 or > 94 || frame.Red(col,y+11) is <= 50 or > 94) continue;
                for (int dx = -1; dx <= 1; dx++)
                    if (StraightStem(frame,x+dx,y) && Instance.Digit(frame.Shape(x+dx,y,8,15,34)) == 1)
                        return true;
                break;
            }
            return false;
        }

        // A clipped round glyph can leave a stem that resembles a 1.
        // On a real 1 the stem continues straight into the bottom of the glyph.
        static bool StraightStem(TraderPixels frame,int x,int y)
        {
            // Sum the column ranges over the nine body rows and compare with mean row ink.
            int sum=0, variation=0;
            for(int i=1;i<=6;i++){
                int min=255,max=0;
                for(int j=4;j<=12;j++){
                    int ink=Math.Max(0,frame.Red(x+i,y+j)-50);
                    min=Math.Min(min,ink);
                    max=Math.Max(max,ink);
                    sum+=ink;
                }
                variation+=max-min;
            }
            return variation*9<sum*.24f;
        }

        // A softened 0 can resemble an 8. Compare the brightest central row
        // with the mean across the body of the glyph, ignoring the outer strokes.
        static int? MiddleStrokeDigit(TraderPixels frame,int x,int y)
        {
            int sum=0, peak=0;
            for(int j=2;j<=12;j++){
                int ink=0;
                for(int i=2;i<=5;i++)ink+=Math.Max(0,frame.Red(x+i,y+j)-34);
                sum+=ink;
                if(j is >=5 and <=9)peak=Math.Max(peak,ink);
            }
            if(sum==0)return null;
            if(peak*11<=sum*.99f)return 0;
            if(peak*11>=sum*1.03f)return 8;
            return null;
        }

        // Downsampling can blur an already thin glyph. Match the original
        // pixels against softened templates, then require the sharp templates
        // to select the same winner after pooling the three alignments.
        int? ResampledDigit(TraderPixels frame,int x,int y,int? check=null,bool consensus=false)
        {
            Span<float> sharp=stackalloc float[10], blurred=stackalloc float[10];
            Span<float> small=stackalloc float[10];
            if(consensus)small.Clear();
            sharp.Clear();
            blurred.Clear();
            for(int dx=-1;dx<=1;dx++){
                var area=frame.Shape(x+dx,y,8,15,34);
                if(check==null)foreach(var (digit,shape) in digits)
                    sharp[digit]=Math.Max(sharp[digit],TraderPixels.Similarity(shape,area));
                foreach(var (digit,shape) in softDigits)
                    blurred[digit]=Math.Max(blurred[digit],TraderPixels.Similarity(shape,area));
                if(consensus)foreach(var (digit,shape) in Compact.Value.digits)
                    small[digit]=Math.Max(small[digit],TraderPixels.Similarity(shape,area));
            }
            int best=0;
            for(int d=1;d<10;d++)if(blurred[d]>blurred[best])best=d;
            if(check!=null){
                // When a compact glyph was accepted, veto a strong conflicting
                // reading rather than turning a blurry 0 into an 8.
                if(blurred[best]>=.98f && blurred[best]-blurred[check.Value]>=.01f)return null;
                return check;
            }
            // Require agreement across all three template banks. Only a clear
            // middle-stroke reading can break a close 0/8 tie for the softened template.
            if(consensus){
                if(blurred[best]<.95f || sharp[best]<.91f || small[best]<.93f)return null;
                for(int d=0;d<10;d++){
                    if(d==best)continue;
                    float gap=blurred[best]-blurred[d], a=sharp[best]-sharp[d], b=small[best]-small[d];
                    if(best is 0 or 8 && d==8-best && blurred[best]>=.978f &&
                        a>=-.01f && b>=-.01f && gap+a+b>=.002f && MiddleStrokeDigit(frame,x,y)==best)continue;
                    if(gap<.009f || a<.002f || b<.002f || gap+a+b<.025f)return null;
                }
                return best;
            }
            if(blurred[best]<.983f || sharp[best]<.93f)return null;
            for(int d=0;d<10;d++)
                if(d!=best && (blurred[best]-blurred[d]<.015f || sharp[best]-sharp[d]<.01f))return null;
            return best;
        }

        // At native UHD the 1.5x downsample moves the digit stem by up to
        // one column. Compare all alignments before accepting a single winner.
        int? UhdDigit(TraderPixels frame,int x,int y){
            Span<float> scores=stackalloc float[10];
            scores.Clear();
            for(int dy=0;dy<=1;dy++)
                for(int dx=-1;dx<=1;dx++){
                    var area=frame.Shape(x+dx,y+dy,8,15,34);
                    foreach(var (digit,shape) in digits)
                        scores[digit]=Math.Max(scores[digit],TraderPixels.Similarity(shape,area));
                }
            int best=0;
            for(int d=1;d<10;d++)if(scores[d]>scores[best])best=d;
            if(scores[best]<.92f)return null;
            for(int d=0;d<10;d++)
                if(d!=best && scores[best]-scores[d]<.025f)return null;
            return best;
        }

        public int? PriceAt(TraderPixels frame, int baseline, TraderPixels.Group[] groups, bool retry = false, bool resampled = false, bool consensus = false, bool uhd = false)
        {
            if (consensus && (frame.Tiny || scale is <.5f or >=1f)) return null;
            if (groups.Length is < 1 or > 3) return null;
            int amount = 0, prior = int.MaxValue;
            foreach (var g in groups)
            {
                // Narrow ones can fall one column below the usual 8-pixel pitch cutoff.
                bool nativeOne = scale == 1 && !compact && !frame.Tiny && g.Right - g.Left == 2;
                bool narrow = nativeOne || (consensus || uhd) && g.Right - g.Left is 2 or 10;
                int length = narrow ? g.Length + 1 : g.Length;
                if (g.Scale <= 0 || g.Scale >= prior || length < 1 || length > (g.Scale == 10000 ? 3 : 2))
                    return null;
                int value = 0;
                for (int i = 0; i < length; i++)
                {
                    int x = narrow ? g.Left - 2 + 8*i : g.DigitX(i);
                    // A native three-column 1 has a short cap above a straight stem.
                    // Its nominal length is zero, so ReadGroup skipped the faint tens check.
                    if (nativeOne && (frame.Red(g.Left,baseline)<=94 || frame.Red(g.Left,baseline+1)<=94 ||
                        frame.Red(g.Left,baseline+4)>94 || !StraightStem(frame,x,baseline) ||
                        FaintOne(frame,x-8,baseline)))return null;
                    if(uhd && narrow && (!StraightStem(frame,x,baseline) || FaintOne(frame,x-8,baseline)))return null;
                    int? digit = uhd ? UhdDigit(frame,x,baseline)
                        : resampled || consensus ? ResampledDigit(frame,x,baseline,consensus:consensus)
                        : frame.Tiny ? SmallDigit(frame, x, baseline) : Digit(frame.Shape(x, baseline, 8, 15, 34));
                    if (narrow && digit != 1) return null;
                    if (digit is null && retry)
                    {
                        int? a = Digit(frame.Shape(g.DigitX(i) - 1, baseline, 8, 15, 34));
                        int? b = Digit(frame.Shape(g.DigitX(i) + 1, baseline, 8, 15, 34));
                        if (a == null || b == null || a == b) digit = a ?? b;
                        if(a==null && b==null && !compact && !frame.Tiny)
                            digit=Digit(frame.Shape(g.DigitX(i),baseline,8,15,34),true);
                    }
                    if (digit is null || (i == 0 && digit == 0)) return null;
                    if (!frame.Tiny && scale < 1) {
                        if (digit == 1 && !StraightStem(frame,x,baseline)) return null;
                        if (retry && digit == 8 && MiddleStrokeDigit(frame,x,baseline) == 0) return null;
                    }
                    if (compact && retry && scale<1) {
                        // Two narrow ones can merge into one eleven-column group.
                        if (digit==1 && g.Length==1 && g.Right-g.Left>=10) return null;
                        if (Instance.ResampledDigit(frame,g.DigitX(i),baseline,digit)==null) return null;
                    }
                    value = value * 10 + digit.Value;
                }
                amount += value * g.Scale;
                prior = g.Scale;
            }
            return amount;
        }

        // Compare both glyphs at a common lower detail level when subpixel
        // rasterization has thinned the strokes. Never infer a missing digit.
        static float[] Soften(float[] source,int width=13)
        {
            var result = new float[source.Length];
            int height=source.Length/width;
            for (int i = 0; i < source.Length; i++)
                for (int y = Math.Max(0,i/width-1); y <= Math.Min(height-1,i/width+1); y++)
                    for (int x = Math.Max(0,i%width-1); x <= Math.Min(width-1,i%width+1); x++)
                        result[i] += source[y*width+x];
            float norm = MathF.Sqrt(TraderPixels.Similarity(result,result));
            if (norm>0) for(int i=0;i<result.Length;i++) result[i]/=norm;
            return result;
        }

        char Identify(float[] cell, bool soft=false)
        {
            float best = 0, second = 0;
            char winner = '?';
            foreach (var (c, variants) in soft ? softened : glyphs)
            {
                float score = 0;
                foreach (var variant in variants) score = Math.Max(score, TraderPixels.Similarity(cell, variant));
                if (score > best) (winner, best, second) = (c, score, best);
                else second = Math.Max(score, second);
            }
            return soft ? (best >= .93f && best - second >= .06f ? winner : '?')
                        : (best >= .91f && best - second >= .10f ? winner : '?');
        }

        static char SmallTimerCell(TraderPixels screen, int i,bool soft=false,bool original=false)
        {
            // Native 720p uses a seven-pixel advance. Score both phases of the resize.
            Span<float> scores = stackalloc float[128];
            scores.Clear();
            for (int y = 273; y <= 274; y++)
                for (int x = 279; x <= 280; x++)
                {
                    var cell = screen.Shape(x + 14*i, y, 13, 27, soft?57:85);
                    if(soft)cell=Soften(cell);
                    var bank=original?Instance:Compact.Value;
                    foreach (var (c, variants) in soft ? bank.softened : bank.glyphs)
                        foreach (var shape in variants)
                            scores[c] = Math.Max(scores[c], TraderPixels.Similarity(cell, shape));
                }
            int best = 0;
            for (int k = 1; k < scores.Length; k++) if (scores[k] > scores[best]) best = k;
            float top = scores[best];
            scores[best] = 0;
            float margin=top;
            foreach (float other in scores) margin=Math.Min(margin,top-other);
            if(!soft)return top>=.73f && margin>=.08f ? (char)best : '?';
            if(original)return top>=.85f && margin>=.025f ? (char)best : '?';
            if(top<.90f || margin<.035f)return '?';
            if(margin<.05f && SmallTimerCell(screen,i,true,true)!=(char)best)return '?';
            return (char)best;
        }

        // The game rounds the timer advance in native pixels before drawing.
        // Correct the accumulated drift, then compare the existing compact glyphs.
        static int ScaledTimerX(int i)=>(int)Math.Round((scale>1?287.5:274.5)+Math.Round(14*scale)*i/scale);
        static char ScaledTimerCell(TraderPixels screen,int i){
            int origin=ScaledTimerX(i);
            Span<float> scores=stackalloc float[128];
            scores.Clear();
            var bank=Compact.Value.glyphs;
            for(int x=origin-2;x<=origin+2;x++)
                for(int y=272;y<=277;y++){
                    var cell=screen.Shape(x,y,13,27,73);
                    foreach(var (letter,variants) in bank)
                        foreach(var sample in variants)
                            scores[letter]=Math.Max(scores[letter],TraderPixels.Similarity(cell,sample));
                }
            int best=0;
            float second=0;
            for(int j=1;j<scores.Length;j++){
                if(scores[j]>scores[best]){second=scores[best];best=j;}
                else second=Math.Max(second,scores[j]);
            }
            return scores[best]>=.76f && scores[best]-second>=.055f?(char)best:'?';
        }

        TimeSpan? ReadTimer(TraderPixels screen, float similarity, bool small,bool scaled=false)
        {
            if (!small && !scaled && similarity < .9f) return null;
            int i = 0;
            int Part(char suffix, int digits)
            {
                int value = 0;
                for (int n = 0; n <= digits; n++)
                {
                    char c = scaled ? ScaledTimerCell(screen,i) : small ? SmallTimerCell(screen, i) : Identify(Cell(screen, i));
                    if (c=='?' && !scaled && scale<1)
                        c=small?SmallTimerCell(screen,i,true):Identify(Soften(screen.Shape(TimerX(i),275,13,27,52)),true);
                    i++;
                    if (c == suffix)
                    {
                        if (n == 0 || (scaled ? screen.Shape(ScaledTimerX(i)+3,275,7,23,110).Any(x=>x>0) :
                            small ? screen.Shape(283+14*i,275,7,23,110).Any(x=>x>0) : !Gap(screen, i))) return -1;
                        i++;
                        return value;
                    }
                    if (n == digits || !char.IsAsciiDigit(c) || (n > 0 && value == 0)) break;
                    value = value * 10 + c - '0';
                }
                return -1;
            }

            int hours = Part('H', 3);
            if (hours < 0) return null;
            int minutes = Part('M', 2);
            if (minutes is < 0 or > 59) return null;
            int seconds = Part('S', 2);
            if (seconds is < 0 or > 59) return null;
            return new TimeSpan(hours, minutes, seconds);
        }
    }
}
