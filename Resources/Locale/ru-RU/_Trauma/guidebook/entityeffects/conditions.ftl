entity-condition-guidebook-has-mob-name = в имени цели есть { $name }

entity-condition-guidebook-inventory-nested = цель одета в предмет, у которого {$condition}

entity-condition-guidebook-inside-area = цель находится внутри зоны

entity-condition-guidebook-has-marking = у цели есть отметина «{$marking}»

entity-condition-guidebook-is-species = цель — {$species}

entity-condition-guidebook-pressure-protection = цель защищена от давления

entity-condition-guidebook-cosmic-cultist = цель — космический культист

entity-condition-shadowling-or-thrall = цель — тенелинг или его раб

entity-condition-not-shadowling-or-thrall = цель — не тенелинг и не его раб

entity-condition-guidebook-is-humanoid = цель — гуманоид

entity-condition-guidebook-hypoport-target = цели можно установить гипопорт

entity-condition-guidebook-cybernetics-blacklist = не является кибернетической конечностью

entity-condition-guidebook-is-awake = цель бодрствует

entity-condition-guidebook-use-delay = у цели нет активной задержки использования «{$id}»

entity-condition-guidebook-organ-slot = у части тела «{$part}» цели {$inverted ->
    [true] нет слота «{$slot}»
    *[false] есть слот «{$slot}»
}

entity-condition-guidebook-moving = цель движется со скоростью не менее { $speed } м/с

entity-condition-guidebook-dna-unstable = ДНК цели нестабильна
entity-condition-guidebook-holding-item = цель держит предмет в руках
entity-condition-guidebook-standing = цель стоит на ногах
entity-condition-guidebook-in-container = цель находится внутри контейнера

entity-condition-guidebook-vital-damage =
    { $max ->
        [2147483648] у цели как минимум { NATURALFIXED($min, 2) } критического урона
        *[other] { $min ->
                [0] у цели не более { NATURALFIXED($max, 2) } критического урона
                *[other] у цели от { NATURALFIXED($min, 2) } до { NATURALFIXED($max, 2) } критического урона
            }
    }
