examine-name = Это [bold]{$name}[/bold]!

examine-name-selfaware = Это вы!

examine-can-see = Глядя на {OBJECT($ent)}, вы видите:

examine-can-see-nothing = {CAPITALIZE(SUBJECT($ent))} совершенно голый!

examine-border-line = ═════════════════════

examine-present-tex = Это [enttex id={$id} size={ $size }/] [bold]{$name}[/bold]!

examine-present = Это [bold]{$name}[/bold]!

examine-present-line = ═══

# TODO: change this dogshit to just map from item slot to string and do the formatting separately
id-examine = • {CAPITALIZE(POSS-ADJ($ent))} { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на поясе.

head-examine = • {CAPITALIZE(POSS-ADJ($ent))} { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на голове.

eyes-examine = • {CAPITALIZE(POSS-ADJ($ent))} { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на глазах.

mask-examine = • {CAPITALIZE(POSS-ADJ($ent))} { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на лице.

neck-examine = • {CAPITALIZE(POSS-ADJ($ent))} { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на шее.

ears-examine = • {CAPITALIZE(POSS-ADJ($ent))} { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на ушах.

jumpsuit-examine = • {CAPITALIZE(POSS-ADJ($ent))} { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} — {SUBJECT($ent)} в этом.

outer-examine = • {CAPITALIZE(POSS-ADJ($ent))} { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на теле.

suitstorage-examine = • {CAPITALIZE(POSS-ADJ($ent))} { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на плече.

back-examine = • {CAPITALIZE(POSS-ADJ($ent))} { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на спине.

gloves-examine = • {CAPITALIZE(POSS-ADJ($ent))} { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на руках.

belt-examine = • {CAPITALIZE(POSS-ADJ($ent))} { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на поясе.

shoes-examine = • {CAPITALIZE(POSS-ADJ($ent))} { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на ногах.

id-card-examine-full = • ID {POSS-ADJ($wearer)}: [bold]{$nameAndJob}[/bold].

examine-can-see-selfaware = Глядя на себя, вы видите:

examine-can-see-nothing-selfaware = Вы совершенно голый!

id-examine-selfaware = • Ваш { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на поясе.

head-examine-selfaware = • Ваш { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на голове.

eyes-examine-selfaware = • Ваши { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на глазах.

mask-examine-selfaware = • Ваш { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на лице.

neck-examine-selfaware = • Ваш { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на шее.

ears-examine-selfaware = • Ваши { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на ушах.

jumpsuit-examine-selfaware = • Ваш { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
}, который на вас надет.

outer-examine-selfaware = • Ваша { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на теле.

suitstorage-examine-selfaware = • Ваш { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на плече.

back-examine-selfaware = • Ваш { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на спине.

gloves-examine-selfaware = • Ваши { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на руках.

belt-examine-selfaware = • Ваш { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на поясе.

shoes-examine-selfaware = • Ваша { $id ->
     [empty] [bold]{$item}[/bold]
    *[other] [enttex id={$id} size={ $size }/][bold]{$item}[/bold]
} на ногах.

comp-hands-examine-empty-selfaware = Вы ничего не держите.

comp-hands-examine-selfaware = Вы держите: { $items }.

humanoid-appearance-component-examine-selfaware = Вы — { $age } { $species }.
