armor-examine-cancel-delayed-knockdown = - [color=green]Полностью отменяет[/color] отложенное сбивание с ног от электрошоковой дубинки.

armor-examine-modify-delayed-knockdown-delay =
    - { $deltasign ->
          [1] [color=green]Увеличивает[/color]
          *[-1] [color=red]Уменьшает[/color]
      } задержку отложенного сбивания с ног от электрошоковой дубинки на [color=lightblue]{NATURALFIXED($amount, 2)} { $amount ->
          [1] сек.
          *[other] сек.
      }[/color].

armor-examine-modify-delayed-knockdown-time =
    - { $deltasign ->
          [1] [color=red]Увеличивает[/color]
          *[-1] [color=green]Уменьшает[/color]
      } время отложенного сбивания с ног от электрошоковой дубинки на [color=lightblue]{NATURALFIXED($amount, 2)} { $amount ->
          [1] сек.
          *[other] сек.
      }[/color].
