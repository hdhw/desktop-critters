namespace DesktopCritters;

// One step of an episode: who does what, and what they say. "*" is the narrator and "crowd" is everyone watching.
public readonly record struct Beat(string Who, string Do, string Line)
{
    public static Beat[] Read(string script) => script.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(row =>
    {
        var parts = row.Split(':', 2, StringSplitOptions.TrimEntries);
        var head = parts[0].Split(' ', 2);
        return new Beat(head[0], head.Length > 1 ? head[1] : "", parts.Length > 1 ? parts[1] : "");
    }).ToArray();
}

// The TV guide. Costumes go to a, b and c in that order. [this|that] picks one at random each time.
public sealed record Show(string Name, string Title, string Wall, string Floor, string Ink, string[] Icon, string[] Costumes, params string[] Episodes)
{
    public int Cast => Costumes.Length;

    // The button that keeps shows coming. It isn't a show itself.
    public static readonly Show Infinite = new("Infinite TV", "SHOWS FOREVER", "#d9d2ff", "#9c82cf", "#d3bfff", [".....", ".K.K.", "K.K.K", ".K.K.", "....."], ["", ""]);

    public static readonly Show[] All =
    [
        new("Cooking", "COOKING WITH CHAOS", "#ffe9c9", "#e0a872", "#ffd49a", ["K.K.K", "K.K.K", "KKKKK", "..K..", "..K.."], ["Chef hat", ""],
            """
            a: welcome to cooking with chaos!!
            a: today we make [soup|cake|a sandwich|hot water]
            b near: what's in it
            a: {food}. and [glue|a sock|batteries|confidence]
            crowd laugh
            b: that's not food
            a mad: ARE U THE CHEF???
            a sneeze
            *: chef {a} has sneezed in the bowl
            b eat: ...ok i'll try it
            *: the judge is chewing. nobody breathes.
            b panic: it's [moving|looking at me|still warm]
            b fly: [needs salt|10/10|i saw god]
            crowd clap
            a: that means they liked it
            """,
            """
            a: today's recipe has one step
            a juggle: step 1. throw everything
            b: and step 2?
            a: there is no step 2
            crowd laugh
            *: the kitchen is now [on fire|legally a swamp|sticky]
            b away: FIRE FIRE FIRE
            a cool: it's called flavor
            b back: i brought water
            b rain
            a mad: MY [SOUP|CAKE|{FOOD}]!!
            a+b fight
            *: this recipe serves 0
            b: ...so do we order pizza
            a love: yes please
            """),
        new("Dating", "LOVE AT FIRST BYTE", "#ffe0ee", "#e58bb4", "#ffc4dd", [".K.K.", "KKKKK", "KKKKK", ".KKK.", "..K.."], ["Top hat,Bow tie", "Flowers"],
            """
            *: {a} and {b} have never met. (they have.)
            a: so... come here often
            b: i live here
            crowd laugh
            a: me too!! wow. fate.
            a near
            a flower: this is for u
            b eat: *eats it*
            *: {b} has eaten the flower
            a: that was [a rental|my grandma's|plastic]
            b: i liked the crunchy part
            crowd laugh
            b: what do u do for work
            a: i [stand here|fall off windows|blink]
            b love: omg. successful.
            a+b cuddle
            *: they will be married by friday
            crowd clap
            """,
            """
            a: my type is [tall|round|anyone]
            b: i'm {b}
            a: that's my type
            crowd laugh
            b: do u have any hobbies
            a trick
            a: that. just that.
            b: i'm looking for someone [rich|normal|on fire]
            a: i have 4 {food}
            crowd gasp: FOUR??
            b near: ...go on
            a sneeze
            *: directly in the face. wow.
            b mad: this date is OVER
            b away
            a: they'll be back
            a: they have my wallet
            crowd laugh
            """),
        new("Soap opera", "DAYS OF OUR PIXELS", "#e8dcff", "#9c82cf", "#d3bfff", ["..K..", "..K..", "KKKKK", "..K..", "..K.."], ["Crown", "Big bow"],
            """
            *: previously: everybody died.
            a: {b}... i have a secret
            b: is it [the money|the baby|ur browser history]
            crowd gasp
            a: i am ur [evil twin|long lost {a}|landlord]
            b panic: NO
            a: YES
            b: NO!!!
            a: ok this is getting long
            crowd laugh
            b: but {a} died in the [taskbar|great restart|recycle bin]
            a cool: i got better
            crowd gasp
            b sneeze
            a: r u crying
            b: allergies. TO LIES.
            *: next time: more yelling
            """,
            """
            b: my {yum}... it's gone
            *: *dramatic music*
            a: who could have done this
            a eat
            crowd gasp
            b mad: it was U
            a: this is a DIFFERENT {yum}
            crowd laugh
            b: i trusted u
            a: i have amnesia
            b: since when
            a: since when what
            b+a fight
            b fly: tell my [mom|plants|tabs] i love them
            *: is this the end of {b}?
            b back: no
            crowd clap
            """),
        new("Nature", "PLANET CRITTER", "#d6f2d8", "#6fae77", "#b5e3ba", ["..K..", ".KKK.", "KKKKK", "..K..", "..K.."], ["", ""],
            """
            *: here we see a wild {a}.
            a: hi
            *: it does not know we are here.
            a: yes i do
            crowd laugh
            *: it begins the ancient dance of its people.
            a dance
            *: a rival approaches.
            b near: whatcha doin
            a: nature stuff
            *: they will now fight for [land|{food}|wifi].
            a: we don't have to
            b: yeah we're good
            *: ...please?
            crowd laugh
            a+b fight
            *: magnificent.
            b: r we getting paid for this
            """,
            """
            *: the {a} can go [3 minutes|a whole day] without {food}.
            a: *already screaming*
            a panic: AAAAAAAA
            *: a new record. 4 seconds.
            crowd laugh
            b eat
            *: nearby, a {b} is feeding.
            a near: can i have some
            b mad: *hisses in {b}*
            *: the {a} plays dead.
            a yawn
            *: ...it has actually fallen asleep.
            b: is it ok
            *: we are not allowed to help.
            b cuddle: *tucks in*
            crowd clap: awwww
            """),
        new("Quiz", "WHO WANTS A SNACK?", "#d8e6ff", "#6c86cf", "#bcd1ff", [".KKK.", "K...K", "..KK.", ".....", "..K.."], ["Party hat,Bow tie", "", "Specs"],
            """
            a: for ONE snack. what is 2 + 2
            b: [purple|yes|a trick]
            a: so close
            crowd laugh
            c: it's 4
            a: no, sorry. it was [tuesday|"yes"|13]
            c mad: WHAT
            a: next question. what color is {c}
            c: i KNOW this one
            b: [loud|wet|{c}]
            a: CORRECT!!
            crowd clap
            c panic: THIS SHOW IS RIGGED
            b dance: i'm so smart
            a: ur prize is one {food}
            b eat
            c away: i'm calling my lawyer
            *: the lawyer is also {c}
            """,
            """
            a: fingers on buzzers!!
            b: we don't have fingers
            c: or buzzers
            crowd laugh
            a: name something in a kitchen
            b: me
            a: when
            b: right after this
            a: ...point for {b}
            c hop: I KNOW! A SPOON!
            a: a WHAT??
            crowd gasp: did they say spoon
            a mad: this is a FAMILY SHOW
            c fly: it's a normal wordddd
            a: we'll be right back
            b: so do i win
            """),
        new("Wrestling", "SATURDAY NIGHT BONK", "#ffd9d2", "#c65d5d", "#ffbdb2", ["K...K", ".K.K.", "..K..", ".K.K.", "K...K"], ["Beanie,Shades", "Crown,Scarf"],
            """
            *: in this corner: THE [CRUSHER|MENACE|DAMP] {a}!
            a dance: i'm gonna win SO hard
            crowd clap
            *: and in that corner: {b}. from accounting.
            b: i was told there'd be {yum}
            crowd laugh
            a mad: PREPARE TO BE BONKED
            b: do u have a coupon for that
            a+b fight
            a fly: [my back|my taxes|my good side]
            crowd gasp: OH NO
            *: {b} WINS! nobody expected it. least of all {b}.
            b: oh no i'm good at this
            a back: respect. u hit like a printer
            b love: thank u
            crowd clap
            """,
            """
            *: tonight: a grudge 9 minutes in the making
            b stare
            a stare: ...
            b: ...
            crowd: [KISS!|FIGHT!|BLINK!]
            a: i can't fight u. ur too cute
            b: that's how i GET u
            crowd gasp
            b+a fight
            a fly: TOLD YOUUUU
            b twirl
            *: a classic move. the [twirl|legal kind|tuesday].
            a back: best of 3?
            b: best of nap
            a yawn: deal
            crowd clap
            """),
        new("News", "THE 6 O'CLOCK MEOWS", "#d5eef5", "#5f9fb5", "#b4dfeb", ["KKKKK", "K.K.K", "KKKKK", "K.K.K", "KKKKK"], ["Bow tie,Specs", "Beanie"],
            """
            a: good evening. i'm {a}. everything is [fine|sticky|loud].
            a: now the weather. {b}?
            b rain: it's raining
            a: where
            b: just on me
            crowd laugh
            a: any good news
            b: i found a [button|crumb|smaller {b}]
            a panic: THIS JUST IN!!
            crowd gasp
            a: ...i can't read
            crowd laugh
            b: let me see. it says "{food}"
            a: my shopping list. i'm so sorry
            *: BREAKING: anchor needs {food}
            a: goodnight. or morning. idk
            """,
            """
            a: top story: the cursor. friend or foe?
            b: i'm live at the cursor
            b: it's [HUGE|pointy|looking at me]
            a: ask it a question
            b: sir. SIR. why
            *: the cursor declined to comment
            crowd laugh
            b panic: IT MOVED
            b fly: BACK TO U {A}
            a: thanks {b}. in sports, {b} just set a record
            crowd clap
            b back: did i win
            a: in a way
            a: now here's {a} with sports
            a cool: thanks {a}
            crowd laugh
            """),
        new("Talent", "CRITTERS GOT TALENT", "#fff0c2", "#d6a63c", "#ffe08c", ["..K..", ".KKK.", "KKKKK", ".KKK.", ".K.K."], ["Shades", "", "Top hat"],
            """
            a: show me something i've never seen
            b trick
            a: i've seen that. i live with u
            crowd laugh
            c: MY TURN. behold
            c juggle
            crowd clap
            a: and what do u call that
            c: [gravity|divorce|juggling, sir]
            b mad: i can sing!!
            b sing: LAAAAAAAA
            a panic: MAKE IT STOP
            *: 3 windows have closed themselves
            c: i liked it
            a: u both win. please leave
            b+c cuddle
            crowd clap
            """,
            """
            a: next up is... what is that
            c hop: it's me. {c}
            a: what's ur talent
            c: standing
            c: ...
            crowd gasp: they're so good
            a sneeze: *weeping* beautiful
            b away: MOVE I CAN DO A FLIP
            b back
            b fly: FLI
            *: that was not a flip
            crowd laugh
            b back: did u see the flip
            a: i saw [a cry for help|a fall|most of it]
            c: i'm still standing btw
            crowd clap: CHAMPION!!
            """),
        new("Court", "JUDGE TINY", "#ecdcc8", "#8f6748", "#dcc3a4", ["KKKKK", ".K.K.", ".K.K.", ".K.K.", "KKKKK"], ["Specs,Scarf", "", ""],
            """
            a: order!! ORDER!!
            b: i'll have the {yum}
            crowd laugh
            c mad: {b} STOLE MY {YUM}
            b eat
            a: did u do it
            b: do what
            a: seems honest to me
            c panic: THEY'RE EATING IT RIGHT NOW
            crowd gasp
            a: i find {c} guilty of [yelling|vibes|being {c}]
            c: I'M THE VICTIM
            a: 5 years of being cute
            c fly: NOOOOO
            b: justice tastes amazing
            crowd laugh
            """,
            """
            a: what is the crime
            b: {c} looked at me weird
            c stare
            b: LIKE THAT
            crowd gasp
            c: that's just my face
            a near: let me see
            a: ...oh it IS weird
            crowd laugh
            c: ur honor i want a lawyer
            b: i'm a lawyer
            c: ur suing me??
            b cool: i'm very busy
            b+c fight
            a: court is now [wrestling|recess|a disco]
            a dance
            crowd clap
            """),
        new("Ghosts", "GHOST GUYS", "#cfc8ea", "#4f4678", "#b5abdb", [".KKK.", "K.K.K", "KKKKK", "KKKKK", "K.K.K"], ["Beanie,Specs", "Scarf"],
            """
            a: we're in the most haunted [folder|corner|tab] on earth
            b: it's 2pm
            crowd laugh
            a: shh. did u hear that
            b: that was my tummy
            a panic: THE TUMMY IS HAUNTED
            *: *spooky wind*
            b: ok who said that
            *: i did
            a+b cuddle: AAAAAAAA
            crowd laugh
            b: are u a ghost
            *: i'm the narrator
            a: that's what a ghost would say
            *: ...ok that's fair
            b away: NOPE NOPE NOPE
            a: this footage will change everything
            crowd clap
            """,
            """
            a: ghost, if ur here, do nothing
            *: ...
            a panic: IT'S HERE
            crowd laugh
            b: my ghost meter says [7|soup|low battery]
            a: out of what
            b: it's a [spoon|phone case|cracker]
            a: ask it what it wants
            b: what do u want
            *: {food}
            a: ...same
            crowd laugh
            b: do we share
            a eat: we share
            *: thank u. i'm so full. boo btw
            a+b cuddle: AAAAAAAA
            crowd clap
            """),
    ];
}
