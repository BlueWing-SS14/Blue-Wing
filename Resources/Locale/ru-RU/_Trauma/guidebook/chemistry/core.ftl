guidebook-nested-effect-description =
    {$chance ->
        [1] { $effect }
        *[other] Имеет шанс { NATURALPERCENT($chance, 2) } на то, чтобы { $effect }
    }{ $conditionCount ->
        [0] {""}
        *[other] {" "}если { $conditions }
    }
