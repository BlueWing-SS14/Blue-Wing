stack-bw-crown = crown

bank-program-name = Bank
bank-atm-title = ATM
bank-atm-model = NT-24 ATM

bank-ui-no-account = Account not found
bank-ui-account = Account
bank-ui-balance = Balance
bank-ui-salary = Per shift
bank-ui-credits = { $amount } cr.
bank-ui-deposit = Deposit
bank-ui-withdraw = Withdraw
bank-ui-transfer = Transfer
bank-ui-target = Recipient's account number
bank-ui-amount = Amount
bank-ui-all = All
bank-ui-held = In hand: { $amount }
bank-ui-available = Available: { $amount }
bank-ui-confirm-deposit = Deposit cash
bank-ui-confirm-withdraw = Dispense cash
bank-ui-confirm-transfer = Send transfer
bank-ui-status-ready = Confirm the operation
bank-ui-status-amount = Enter the amount
bank-ui-status-target = Enter the account number
bank-ui-status-self = This account is your own
bank-ui-status-funds = Insufficient funds
bank-ui-status-no-cash = Hold crowns in your hand
bank-ui-status-not-enough-cash = Not enough cash
bank-ui-slot-empty = No cash
bank-ui-slot-tooltip = Deposit all crowns from your hand

bank-lobby-balance = Balance: { $amount }

bank-no-account = You do not have a bank account.
bank-invalid-amount = Invalid amount.
bank-busy = The bank is still processing your last request.
bank-operation-failed = The bank could not process the operation.
bank-insufficient-funds = Insufficient funds.
bank-no-cash = You are not holding any crowns.
bank-not-enough-cash = You are not holding that many crowns.
bank-deposit-success = Deposited { $amount } cr.
bank-withdraw-success = Withdrew { $amount } cr.
bank-transfer-self = You cannot transfer crowns to your own account.
bank-transfer-unavailable = The recipient's account cannot accept this transfer.
bank-transfer-success = Sent { $amount } cr. to account { $account }.
bank-transfer-received = Received { $amount } cr. from account { $account }.
bank-salary-received = { $share ->
    [100] Your shift salary of { $amount } cr. has been paid. Balance: { $balance } cr.
   *[other] Your salary of { $amount } cr. for { $share }% of the shift has been paid. Balance: { $balance } cr.
}
