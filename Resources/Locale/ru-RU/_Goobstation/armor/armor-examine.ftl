armor-examine-cancel-delayed-knockdown = - [color=green]Полностью отменяет[/color] отложенное падение от удара дубинкой-шокером.

armor-examine-modify-delayed-knockdown-delay =
    - { $deltasign ->
          [1] [color=green]Увеличивает[/color]
          *[-1] [color=red]Уменьшает[/color]
      } задержку перед падением от удара дубинкой-шокером на [color=lightblue]{NATURALFIXED($amount, 2)} { $amount ->
          [1] сек.
          *[other] сек.
      }[/color].

armor-examine-modify-delayed-knockdown-time =
    - { $deltasign ->
          [1] [color=red]Увеличивает[/color]
          *[-1] [color=green]Уменьшает[/color]
      } время, которое вы пролежите после удара дубинкой-шокером, на [color=lightblue]{NATURALFIXED($amount, 2)} { $amount ->
          [1] сек.
          *[other] сек.
      }[/color].
