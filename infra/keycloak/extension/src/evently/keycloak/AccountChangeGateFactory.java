package evently.keycloak;

public class AccountChangeGateFactory extends GateFactory {

    public AccountChangeGateFactory() {
        super("evently-account-change-gate", "Evently account change gate",
                "Changes to authenticators, password and email need the current code, or a link sent to the mailbox.",
                new AccountChangeGate());
    }
}
