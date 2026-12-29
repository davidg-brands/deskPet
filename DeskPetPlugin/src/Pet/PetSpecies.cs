namespace Loupedeck.DeskPetPlugin
{
    using System;
    using System.Linq;

    public enum EarStyle
    {
        None,
        Pointy,      // cat
        BigPointy,   // husky, corgi, sphynx
        Floppy,      // retriever, dalmatian
        SmallFloppy, // pug
        Tall,        // bunny
        Lop,         // lop bunny
        Round,       // hamster, bear
        BigRound,    // koala
        Coil,        // snake: no ears, a coiled body curled under the head
        Crest,       // cockatiel, cardinal, blue jay
        Fins,        // fish: dorsal fin on top, a fin each side
    }

    public enum CoatPattern
    {
        None,
        Stripes,  // tabby
        Points,   // siamese: dark ears and muzzle
        Patches,  // calico, panda hamster
        Spots,    // dalmatian
        Mask,     // pug: dark muzzle
        EyePatch, // dutch bunny, panda: dark patches over the eyes
        Mane,     // lionhead, teddy: fluffy ring around the head
        Bands,    // clownfish, angelfish: vertical stripes
        Cheeks,   // cockatiel, zebra finch: coloured cheek spots
    }

    public enum NoseStyle
    {
        None,   // fish
        Small,  // little pink triangle
        Button, // big dark dog nose
        Beak,   // bird: no mouth, the beak does the job
        Snake,  // two nostrils and a flicking forked tongue
    }

    public enum Food
    {
        Fish,
        Bone,
        Carrot,
        Seeds,
        Flakes,
        Honey,
        Worm,
        Egg,
    }

    public enum Toy
    {
        Yarn,
        TennisBall,
        WillowBall,
        Wheel,
        Castle,
        BeachBall,
        Bell,
        Log,
    }

    public sealed class Breed
    {
        public Breed(String id, String name, BitmapColor body, BitmapColor? accent = null, CoatPattern pattern = CoatPattern.None,
            EarStyle? ears = null, BitmapColor? muzzle = null, BitmapColor? accent2 = null, BitmapColor? earColor = null, BitmapColor? innerEar = null)
        {
            this.Id = id;
            this.Name = name;
            this.Body = body;
            this.Accent = accent ?? body;
            this.Accent2 = accent2 ?? this.Accent;
            this.Muzzle = muzzle;
            this.Pattern = pattern;
            this.EarsOverride = ears;
            this.EarColor = earColor;
            this.InnerEar = innerEar;
        }

        public String Id { get; }
        public String Name { get; }
        public BitmapColor Body { get; }
        public BitmapColor Accent { get; }
        public BitmapColor Accent2 { get; }

        public BitmapColor? Muzzle { get; }
        public CoatPattern Pattern { get; }
        public EarStyle? EarsOverride { get; }
        public BitmapColor? EarColor { get; }
        public BitmapColor? InnerEar { get; }
    }

    public sealed class Species
    {
        public Species(String id, String name, EarStyle ears, NoseStyle nose, Boolean whiskers, BitmapColor innerEar, Food food, Toy toy, String[] names, Breed[] breeds,
            Single scale = 1f, Single headY = 56, Boolean tongue = false)
        {
            this.Id = id;
            this.Name = name;
            this.Ears = ears;
            this.Nose = nose;
            this.Whiskers = whiskers;
            this.InnerEar = innerEar;
            this.Breeds = breeds;
            this.Scale = scale;
            this.HeadY = headY;
            this.Tongue = tongue;
            this.Food = food;
            this.Toy = toy;
            this.Names = names;
        }

        public String Id { get; }
        public String Name { get; }
        public EarStyle Ears { get; }
        public NoseStyle Nose { get; }
        public Boolean Whiskers { get; }
        public BitmapColor InnerEar { get; }
        public Breed[] Breeds { get; }

        // Tall-eared animals are drawn a little smaller and lower so the ears fit on the key.
        public Single Scale { get; }
        public Single HeadY { get; }
        public Boolean Tongue { get; }

        // What the Feed and Play keys show for this animal.
        public Food Food { get; }
        public Toy Toy { get; }

        // Names offered by the Choose Name menu, 8 to fill the keypad.
        public String[] Names { get; }

        public EarStyle EarsFor(Breed breed) => breed.EarsOverride ?? this.Ears;

        public Breed FindBreed(String id) => this.Breeds.FirstOrDefault(b => b.Id == id) ?? this.Breeds[0];
    }

    // 8 animals x 8 breeds, so each menu page fills the 8 keys next to Back.
    public static class PetCatalog
    {
        private static BitmapColor C(Int32 r, Int32 g, Int32 b) => new BitmapColor(r, g, b);

        private static readonly BitmapColor White = C(245, 245, 245);
        private static readonly BitmapColor Black = C(40, 40, 46);
        private static readonly BitmapColor Pink = C(255, 170, 185);

        public static readonly Species[] All =
        {
            new Species("cat", "Cat", EarStyle.Pointy, NoseStyle.Small, whiskers: true, innerEar: Pink, food: Food.Fish, toy: Toy.Yarn, names: new[] { "Whiskers", "Pumpkin", "Shadow", "Marmalade", "Pepper", "Smudge", "Clover", "Velvet" }, breeds: new[]
            {
                new Breed("tabby", "Tabby", C(240, 160, 70), C(190, 100, 40), CoatPattern.Stripes, muzzle: C(255, 225, 190)),
                new Breed("siamese", "Siamese", C(245, 230, 205), C(95, 70, 60), CoatPattern.Points),
                new Breed("tuxedo", "Tuxedo", Black, muzzle: White),
                new Breed("calico", "Calico", White, C(235, 140, 60), CoatPattern.Patches, accent2: Black),
                new Breed("russianblue", "Russian Blue", C(140, 155, 175)),
                new Breed("persian", "Persian", C(250, 240, 230), C(235, 225, 215), CoatPattern.Mane),
                new Breed("black", "Black Cat", Black),
                new Breed("sphynx", "Sphynx", C(235, 200, 190), ears: EarStyle.BigPointy),
            }),

            new Species("dog", "Dog", EarStyle.Floppy, NoseStyle.Button, whiskers: false, innerEar: Pink, food: Food.Bone, toy: Toy.TennisBall, names: new[] { "Cookie", "Rusty", "Maple", "Scout", "Bailey", "Ziggy", "Teddy", "Pickles" }, tongue: true, breeds: new[]
            {
                new Breed("golden", "Golden Retriever", C(235, 185, 95), C(205, 145, 65), muzzle: C(250, 215, 150)),
                new Breed("dalmatian", "Dalmatian", White, Black, CoatPattern.Spots),
                new Breed("husky", "Husky", C(120, 130, 145), ears: EarStyle.BigPointy, muzzle: White),
                new Breed("corgi", "Corgi", C(235, 150, 70), ears: EarStyle.BigPointy, muzzle: White),
                new Breed("pug", "Pug", C(225, 195, 150), Black, CoatPattern.Mask, EarStyle.SmallFloppy),
                new Breed("beagle", "Beagle", C(215, 150, 80), C(120, 80, 50), muzzle: White),
                new Breed("blacklab", "Black Lab", Black, C(30, 30, 34)),
                new Breed("poodle", "Poodle", C(250, 235, 220), C(240, 220, 200), CoatPattern.Mane),
            }),

            new Species("bunny", "Bunny", EarStyle.Tall, NoseStyle.Small, whiskers: true, innerEar: Pink, food: Food.Carrot, toy: Toy.WillowBall, names: new[] { "Cotton", "Nutmeg", "Button", "Parsley", "Truffle", "Bramble", "Daisy", "Marshmallow" }, scale: 0.85f, headY: 62, breeds: new[]
            {
                new Breed("snowball", "Snowball", White),
                new Breed("dutch", "Dutch", White, Black, CoatPattern.EyePatch),
                new Breed("lop", "Lop", C(185, 140, 100), C(160, 115, 80), ears: EarStyle.Lop, muzzle: C(235, 210, 185)),
                new Breed("lionhead", "Lionhead", C(200, 200, 205), C(170, 170, 180), CoatPattern.Mane),
                new Breed("chocolate", "Chocolate", C(120, 80, 55), muzzle: C(165, 120, 90)),
                new Breed("agouti", "Wild Grey", C(150, 135, 120), muzzle: C(225, 215, 200)),
                new Breed("harlequin", "Harlequin", C(235, 150, 70), Black, CoatPattern.EyePatch),
                new Breed("himalayan", "Himalayan", White, C(60, 55, 60), CoatPattern.Points),
            }),

            new Species("hamster", "Hamster", EarStyle.Round, NoseStyle.Small, whiskers: true, innerEar: Pink, food: Food.Seeds, toy: Toy.Wheel, names: new[] { "Peanut", "Squeaky", "Acorn", "Pudding", "Crumbs", "Waffle", "Hazel", "Pip" }, breeds: new[]
            {
                new Breed("golden", "Golden", C(230, 165, 80), muzzle: C(255, 235, 205)),
                new Breed("panda", "Panda", White, Black, CoatPattern.Patches),
                new Breed("dwarf", "Dwarf Grey", C(160, 160, 165), C(110, 110, 118), CoatPattern.Stripes, muzzle: C(235, 235, 235)),
                new Breed("teddy", "Teddy Bear", C(215, 170, 120), C(190, 140, 90), CoatPattern.Mane, muzzle: C(245, 225, 200)),
                new Breed("black", "Black", Black, muzzle: C(80, 80, 88)),
                new Breed("cream", "Cream", C(250, 225, 180), muzzle: White),
                new Breed("robo", "Roborovski", C(215, 180, 130), muzzle: White),
                new Breed("winterwhite", "Winter White", C(235, 235, 240), C(150, 150, 160), CoatPattern.Stripes),
            }),

            // Fish: earColor is the fin colour.
            new Species("fish", "Fish", EarStyle.Fins, NoseStyle.None, whiskers: false, innerEar: White, food: Food.Flakes, toy: Toy.Castle, names: new[] { "Splash", "Ripple", "Sunny", "Pebble", "Finley", "Misty", "Skipper", "Puddle" }, scale: 0.9f, headY: 58, breeds: new[]
            {
                new Breed("goldfish", "Goldfish", C(250, 150, 40), earColor: C(255, 195, 100)),
                new Breed("clownfish", "Clownfish", C(245, 120, 30), White, CoatPattern.Bands, earColor: C(215, 90, 20)),
                new Breed("betta", "Betta", C(70, 80, 200), earColor: C(170, 70, 215)),
                new Breed("angelfish", "Angelfish", C(220, 220, 225), Black, CoatPattern.Bands, earColor: C(185, 185, 195)),
                new Breed("bluetang", "Blue Tang", C(40, 110, 220), earColor: C(250, 210, 40)),
                new Breed("puffer", "Pufferfish", C(230, 210, 140), C(120, 100, 60), CoatPattern.Spots, muzzle: White, earColor: C(240, 225, 170)),
                new Breed("koi", "Koi", White, C(240, 110, 40), CoatPattern.Patches, earColor: C(235, 235, 240)),
                new Breed("guppy", "Guppy", C(150, 175, 165), earColor: C(240, 90, 150)),
            }),

            new Species("bear", "Bear", EarStyle.Round, NoseStyle.Button, whiskers: false, innerEar: C(120, 85, 60), food: Food.Honey, toy: Toy.BeachBall, names: new[] { "Honey", "Cocoa", "Timber", "Chestnut", "Mocha", "Bumble", "Cuddles", "Forest" }, breeds: new[]
            {
                new Breed("brown", "Brown Bear", C(140, 95, 60), muzzle: C(195, 150, 105)),
                new Breed("polar", "Polar Bear", White, innerEar: C(215, 215, 220)),
                new Breed("panda", "Panda", White, Black, CoatPattern.EyePatch, earColor: Black, innerEar: Black),
                new Breed("black", "Black Bear", Black, muzzle: C(170, 135, 100), innerEar: Black),
                new Breed("grizzly", "Grizzly", C(165, 120, 75), C(200, 160, 110), CoatPattern.Mane, muzzle: C(210, 175, 130)),
                new Breed("koala", "Koala", C(160, 160, 170), ears: EarStyle.BigRound, innerEar: White),
                new Breed("teddy", "Teddy", C(215, 165, 100), muzzle: C(245, 215, 170)),
                new Breed("redpanda", "Red Panda", C(195, 85, 40), White, CoatPattern.Cheeks, muzzle: White, innerEar: White),
            }),

            // Birds: muzzle is the face or breast colour around the beak.
            new Species("bird", "Bird", EarStyle.None, NoseStyle.Beak, whiskers: false, innerEar: White, food: Food.Worm, toy: Toy.Bell, names: new[] { "Chirpy", "Mango", "Kiwi", "Feathers", "Peep", "Whistle", "Breezy", "Echo" }, breeds: new[]
            {
                new Breed("budgie", "Budgie", C(120, 205, 90), muzzle: C(250, 230, 90)),
                new Breed("cockatiel", "Cockatiel", C(250, 225, 110), C(245, 130, 50), CoatPattern.Cheeks, EarStyle.Crest),
                new Breed("canary", "Canary", C(255, 225, 60)),
                new Breed("lovebird", "Lovebird", C(110, 195, 95), muzzle: C(250, 120, 90)),
                new Breed("cardinal", "Cardinal", C(215, 40, 40), Black, CoatPattern.Mask, EarStyle.Crest),
                new Breed("bluejay", "Blue Jay", C(70, 130, 215), ears: EarStyle.Crest, muzzle: White),
                new Breed("robin", "Robin", C(140, 120, 105), muzzle: C(235, 110, 50)),
                new Breed("zebrafinch", "Zebra Finch", C(165, 165, 170), C(240, 140, 60), CoatPattern.Cheeks),
            }),

            // Snakes: Bands also stripe the coiled body.
            new Species("snake", "Snake", EarStyle.Coil, NoseStyle.Snake, whiskers: false, innerEar: White, food: Food.Egg, toy: Toy.Log, names: new[] { "Noodle", "Pretzel", "Twist", "Zigzag", "Jade", "Ribbon", "Sage", "Curly" }, scale: 0.9f, headY: 48, breeds: new[]
            {
                new Breed("ballpython", "Ball Python", C(125, 95, 60), C(205, 170, 110), CoatPattern.Patches),
                new Breed("corn", "Corn Snake", C(235, 125, 70), C(195, 55, 40), CoatPattern.Spots),
                new Breed("greentree", "Green Tree Python", C(70, 175, 80), White, CoatPattern.Spots),
                new Breed("king", "King Snake", Black, C(245, 240, 225), CoatPattern.Bands),
                new Breed("milk", "Milk Snake", C(210, 50, 45), Black, CoatPattern.Bands),
                new Breed("garter", "Garter Snake", C(70, 95, 70), C(240, 220, 90), CoatPattern.Stripes),
                new Breed("albino", "Albino", C(250, 240, 215), C(250, 200, 90), CoatPattern.Patches),
                new Breed("hognose", "Hognose", C(195, 155, 105), C(115, 85, 55), CoatPattern.Spots),
            }),
        };

        public static Species FindSpecies(String id) => All.FirstOrDefault(s => s.Id == id) ?? All[0];
    }
}
