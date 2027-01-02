alerts-mood-name = Mood
alerts-mood-desc = Click to see what affects it.

mood-show-level = My mood is { $level }.
mood-show-empty = Nothing special is going on.
mood-show-positive = [color=#93B889]{ $text }[/color]
mood-show-negative = [color=#D0604F]{ $text }[/color]

mood-level-1 = as bad as it gets
mood-level-2 = terrible
mood-level-3 = bad
mood-level-4 = so-so
mood-level-5 = normal
mood-level-6 = decent
mood-level-7 = good
mood-level-8 = excellent
mood-level-9 = wonderful

mood-effect-starving = I want to eat.
mood-effect-parched = I want to drink.
mood-effect-health-light = My scrapes ache.
mood-effect-health-moderate = My wounds hurt, it's hard to think of anything else.
mood-effect-health-heavy = My whole body is in agony.
mood-effect-handcuffed = My hands are bound.
mood-effect-on-fire = I'm on fire!
mood-effect-cream-pied = There's cream on my face. Very funny.
mood-effect-attacked = I was attacked recently.
mood-effect-defeated = I got beaten up, and I can't forget it.
mood-effect-victorious = I won my last fight.
mood-effect-witnessed-death = Someone died before my eyes.
mood-effect-suffocating = I can't breathe!
mood-effect-slipped = Falling over nothing is embarrassing.
mood-effect-vomited = I threw up recently.
mood-effect-hugged = Hugs are warm.
mood-effect-pet-animal = Petting someone is always nice.
mood-effect-ethanol = Drinking dulls the worries.
mood-effect-narcotic = The world feels softer and brighter.
mood-effect-psicodine = My anxieties have faded.
mood-effect-happiness = I'm overflowing with happiness.
mood-effect-tasty-meal = A tasty meal warms the soul.
mood-effect-real-meat = Real meat! That only happens on holidays.
mood-effect-synth-meat = Synthmeat. Almost like food.
mood-effect-nutrient-paste = Full and miserable. Was that really food?
mood-effect-tasty-snack = That snack hit the spot.
mood-effect-tasty-drink = That was a great drink.
mood-effect-awful-food = There's a foul taste in my mouth.
mood-effect-music = There's nice music playing.
mood-effect-rested = Sleeping in a bed did me good.
mood-effect-smoking = Smoking calms me down.
mood-effect-plushie = A plushie is a comfort.
mood-effect-saved-life = I brought someone back to life!
mood-effect-revived = I was brought back from the dead.

entity-effect-guidebook-mood = { $positive ->
    [true] { $chance ->
        [1] Improves
       *[other] improve
    }
   *[false] { $chance ->
        [1] Worsens
       *[other] worsen
    }
} mood

mood-thought = "{ $thought }"

mood-thought-bad-person-1 = { CAPITALIZE(SUBJECT($target)) } { CONJUGATE-BASIC($target, "annoy", "annoys") } me.
mood-thought-bad-person-2 = Oh great, { $target } again.
mood-thought-bad-person-3 = Why { CONJUGATE-BE($target) } { $target } looking at me like that?
mood-thought-bad-person-4 = I can't stand the sight of { OBJECT($target) }.
mood-thought-bad-person-5 = { $target } { CONJUGATE-BE($target) } definitely up to something.
mood-thought-bad-person-6 = If { $target } { CONJUGATE-BASIC($target, "start", "starts") } talking to me, I'll snap.
mood-thought-bad-person-7 = What { CONJUGATE-BE($target) } { SUBJECT($target) } even doing here?
mood-thought-bad-person-8 = I have no energy to talk, and now there's { $target }.
mood-thought-bad-person-9 = Just looking at { OBJECT($target) } makes me sick.
mood-thought-bad-person-10 = I hope { $target } just { CONJUGATE-BASIC($target, "walk", "walks") } past.

mood-thought-bad-corpse-1 = So this is how it ends.
mood-thought-bad-corpse-2 = { $target }... Who's next?
mood-thought-bad-corpse-3 = I don't want to look at this.
mood-thought-bad-corpse-4 = And nobody cares.

mood-thought-bad-place-1 = These walls are closing in.
mood-thought-bad-place-2 = When will this shift end...
mood-thought-bad-place-3 = The hum of the vents is driving me mad.
mood-thought-bad-place-4 = Everything here looks grey.
mood-thought-bad-place-5 = Nothing works out today.
mood-thought-bad-place-6 = Leave me alone.
mood-thought-bad-place-7 = Even the light here is awful.
mood-thought-bad-place-8 = Who even agrees to work on this station?

mood-thought-good-person-1 = It's nice to have { $target } around.
mood-thought-good-person-2 = { $target } { CONJUGATE-BASIC($target, "look", "looks") } good today.
mood-thought-good-person-3 = I like { OBJECT($target) }.
mood-thought-good-person-4 = { $target } { CONJUGATE-BASIC($target, "seem", "seems") } to know what { SUBJECT($target) } { CONJUGATE-BE($target) } doing.
mood-thought-good-person-5 = Oh, { $target }! I should say hello.
mood-thought-good-person-6 = As long as { $target } { CONJUGATE-BE($target) } here, things will be fine.
mood-thought-good-person-7 = The shift goes by faster in company like this.
mood-thought-good-person-8 = I wonder how { $target } { CONJUGATE-BE($target) } doing.

mood-thought-good-corpse-1 = I should get { OBJECT($target) } to a doctor. It's not too late.
mood-thought-good-corpse-2 = Hang on, { $target }. We'll figure something out.
mood-thought-good-corpse-3 = The doctors have saved worse.

mood-thought-good-place-1 = It's actually cosy here.
mood-thought-good-place-2 = It's a good shift today.
mood-thought-good-place-3 = Even the hum of the vents sounds pleasant today.
mood-thought-good-place-4 = Everything will work out.
mood-thought-good-place-5 = I feel like doing something useful.
mood-thought-good-place-6 = It hasn't been this calm in a while.
