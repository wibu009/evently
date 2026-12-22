/**
 * This file has been claimed for ownership from @keycloakify/login-ui version 250004.8.0.
 * To relinquish ownership and restore this file to its original content, run the following command:
 *
 * $ npx keycloakify own --path "login/components/Template/Template.tsx" --revert
 */

import type { ReactNode } from "react";
import { useEffect, useRef, useState } from "react";
import { clsx } from "@keycloakify/login-ui/tools/clsx";
import { kcSanitize } from "@keycloakify/login-ui/kcSanitize";
import { useSetClassName } from "@keycloakify/login-ui/tools/useSetClassName";
import { useInitializeTemplate } from "./useInitializeTemplate";
import { useKcClsx } from "@keycloakify/login-ui/useKcClsx";
import { useI18n } from "../../i18n";
import type { EventlyCustomMessageKey } from "../../locales/types";
import { useKcContext } from "../../KcContext";

type AppKey = "storefront" | "studio" | "console";
type KcThemeMode = "light" | "dark";

const KC_THEME_KEY = "evently-kc-theme";

function readInitialTheme(): KcThemeMode {
    try {
        const stored = localStorage.getItem(KC_THEME_KEY);
        if (stored === "light" || stored === "dark") {
            return stored;
        }
        if (typeof window !== "undefined" && window.matchMedia?.("(prefers-color-scheme: dark)").matches) {
            return "dark";
        }
    } catch {
        // Storage may be restricted in private browsing contexts.
    }
    return "light";
}

interface AppCopyKeys {
    key: AppKey;
    labelKey: EventlyCustomMessageKey;
    eyebrowKey: EventlyCustomMessageKey;
    headlineKey: EventlyCustomMessageKey;
    subKey: EventlyCustomMessageKey;
    pointKeys: EventlyCustomMessageKey[];
}

/** One identity, three doors: the panel says which app you are signing in to. */
function appFor(clientId: string | undefined): AppCopyKeys {
    switch (clientId) {
        case "evently-studio":
            return {
                key: "studio",
                labelKey: "evStudioLabel",
                eyebrowKey: "evStudioEyebrow",
                headlineKey: "evStudioHeadline",
                subKey: "evStudioSub",
                pointKeys: ["evStudioPoint1", "evStudioPoint2", "evStudioPoint3"]
            };
        case "evently-console":
            return {
                key: "console",
                labelKey: "evConsoleLabel",
                eyebrowKey: "evConsoleEyebrow",
                headlineKey: "evConsoleHeadline",
                subKey: "evConsoleSub",
                pointKeys: ["evConsolePoint1", "evConsolePoint2", "evConsolePoint3"]
            };
        default:
            return {
                key: "storefront",
                labelKey: "evStorefrontLabel",
                eyebrowKey: "evStorefrontEyebrow",
                headlineKey: "evStorefrontHeadline",
                subKey: "evStorefrontSub",
                pointKeys: ["evStorefrontPoint1", "evStorefrontPoint2", "evStorefrontPoint3"]
            };
    }
}

function ThemeIcon({ mode }: { mode: KcThemeMode }) {
    if (mode === "dark") {
        return (
            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
                <circle cx="12" cy="12" r="4" />
                <path d="M12 2v2M12 20v2M4.93 4.93l1.41 1.41M17.66 17.66l1.41 1.41M2 12h2M20 12h2M6.34 17.66l-1.41 1.41M19.07 4.93l-1.41 1.41" />
            </svg>
        );
    }
    return (
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <path d="M12 3a6 6 0 0 0 9 9 9 9 0 1 1-9-9Z" />
        </svg>
    );
}

function GlobeIcon() {
    return (
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <circle cx="12" cy="12" r="10" />
            <path d="M12 2a14.5 14.5 0 0 0 0 20 14.5 14.5 0 0 0 0-20" />
            <path d="M2 12h20" />
        </svg>
    );
}

function ChevronDownIcon({ className }: { className?: string }) {
    return (
        <svg className={className} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <path d="m6 9 6 6 6-6" />
        </svg>
    );
}

function CheckIcon() {
    return (
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.4" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <path d="M20 6 9 17l-5-5" />
        </svg>
    );
}

export function Template(props: {
    displayInfo?: boolean;
    displayMessage?: boolean;
    displayRequiredFields?: boolean;
    headerNode: ReactNode;
    socialProvidersNode?: ReactNode;
    infoNode?: ReactNode;
    documentTitle?: string;
    bodyClassName?: string;
    children: ReactNode;
}) {
    const {
        displayInfo = false,
        displayMessage = true,
        displayRequiredFields = false,
        headerNode,
        socialProvidersNode = null,
        infoNode = null,
        documentTitle,
        bodyClassName,
        children
    } = props;

    const { kcContext } = useKcContext();
    const { msg, msgStr, currentLanguage, enabledLanguages } = useI18n();
    const { kcClsx } = useKcClsx();

    const [themeMode, setThemeMode] = useState<KcThemeMode>(readInitialTheme);
    const [localeOpen, setLocaleOpen] = useState(false);
    const localeRef = useRef<HTMLDivElement>(null);

    useEffect(() => {
        document.title =
            documentTitle ?? msgStr("loginTitle", kcContext.realm.displayName || kcContext.realm.name);
    }, []);

    useEffect(() => {
        document.documentElement.dataset.theme = themeMode;
        document.documentElement.style.colorScheme = themeMode;
        try {
            localStorage.setItem(KC_THEME_KEY, themeMode);
        } catch {
            // Ignore storage failures.
        }
    }, [themeMode]);

    useEffect(() => {
        document.documentElement.lang = currentLanguage.languageTag;
    }, [currentLanguage.languageTag]);

    useEffect(() => {
        if (!localeOpen) return;
        const onMouseDown = (event: MouseEvent) => {
            if (!localeRef.current?.contains(event.target as Node)) {
                setLocaleOpen(false);
            }
        };
        const onKeyDown = (event: KeyboardEvent) => {
            if (event.key === "Escape") {
                setLocaleOpen(false);
            }
        };
        document.addEventListener("mousedown", onMouseDown);
        document.addEventListener("keydown", onKeyDown);
        return () => {
            document.removeEventListener("mousedown", onMouseDown);
            document.removeEventListener("keydown", onKeyDown);
        };
    }, [localeOpen]);

    const app = appFor(kcContext.client?.clientId);

    useSetClassName({
        qualifiedName: "html",
        className: clsx(kcClsx("kcHtmlClass"), "evently-keycloak")
    });

    useSetClassName({
        qualifiedName: "body",
        className: clsx(bodyClassName ?? kcClsx("kcBodyClass"), "evently-keycloak", `evently-app-${app.key}`)
    });

    const { isReadyToRender } = useInitializeTemplate();

    if (!isReadyToRender) {
        return null;
    }

    return (
        <div className={clsx(kcClsx("kcLoginClass"), "ev-shell")}>
            <aside className="ev-poster" aria-hidden="true">
                <div className="ev-brand">
                    <span className="ev-brand-mark">e</span>
                    <span>
                        <span className="ev-brand-name">evently</span>
                        <span className="ev-brand-app">{msgStr(app.labelKey)}</span>
                    </span>
                </div>
                <div className="ev-poster-body">
                    <p className="ev-headline">{msgStr(app.headlineKey)}</p>
                    <p className="ev-sub">{msgStr(app.subKey)}</p>
                    <ul className="ev-points">
                        {app.pointKeys.map(pointKey => (
                            <li key={pointKey}>{msgStr(pointKey)}</li>
                        ))}
                    </ul>
                </div>
                <p className="ev-footer">{msgStr("evFooterSecured")}</p>
            </aside>
            <main className="ev-main">
                <div className={clsx(kcClsx("kcFormCardClass"), "ev-card")}>
                    <header className={clsx(kcClsx("kcFormHeaderClass"), "ev-card-header")}>
                        <div className="ev-card-topbar">
                            <p className="ev-eyebrow">{msgStr(app.eyebrowKey)}</p>
                            <div className="ev-topbar-actions">
                                {enabledLanguages.length > 1 && (
                                    <div ref={localeRef} className={kcClsx("kcLocaleMainClass")} id="kc-locale">
                                        <div id="kc-locale-wrapper" className={kcClsx("kcLocaleWrapperClass")}>
                                            <div
                                                id="kc-locale-dropdown"
                                                className={kcClsx("kcLocaleDropDownClass")}
                                            >
                                                <button
                                                    type="button"
                                                    tabIndex={0}
                                                    id="kc-current-locale-link"
                                                    className="ev-locale-trigger"
                                                    aria-label={msgStr("languages")}
                                                    aria-haspopup="menu"
                                                    aria-expanded={localeOpen}
                                                    aria-controls="language-switch1"
                                                    onClick={() => setLocaleOpen(open => !open)}
                                                >
                                                    <GlobeIcon />
                                                    <span className="ev-locale-code">
                                                        {currentLanguage.languageTag.slice(0, 2).toUpperCase()}
                                                    </span>
                                                    <ChevronDownIcon
                                                        className={clsx("ev-locale-chevron", localeOpen && "is-open")}
                                                    />
                                                </button>
                                                <ul
                                                    role="menu"
                                                    tabIndex={-1}
                                                    aria-labelledby="kc-current-locale-link"
                                                    id="language-switch1"
                                                    className={clsx("ev-locale-menu", kcClsx("kcLocaleListClass"))}
                                                    data-open={localeOpen ? "true" : "false"}
                                                >
                                                    {enabledLanguages.map(({ languageTag, label, href }, i) => {
                                                        const isActive = languageTag === currentLanguage.languageTag;
                                                        return (
                                                            <li
                                                                key={languageTag}
                                                                className={kcClsx("kcLocaleListItemClass")}
                                                                role="none"
                                                            >
                                                                <a
                                                                    role="menuitem"
                                                                    id={`language-${i + 1}`}
                                                                    className={clsx(
                                                                        "ev-locale-option",
                                                                        kcClsx("kcLocaleItemClass"),
                                                                        isActive && "is-active"
                                                                    )}
                                                                    aria-current={isActive ? "true" : undefined}
                                                                    href={href}
                                                                    onClick={() => setLocaleOpen(false)}
                                                                >
                                                                    <span className="ev-locale-badge" aria-hidden="true">
                                                                        {languageTag.slice(0, 2).toUpperCase()}
                                                                    </span>
                                                                    <span className="ev-locale-label">{label}</span>
                                                                    {isActive && (
                                                                        <span className="ev-locale-check" aria-hidden="true">
                                                                            <CheckIcon />
                                                                        </span>
                                                                    )}
                                                                </a>
                                                            </li>
                                                        );
                                                    })}
                                                </ul>
                                            </div>
                                        </div>
                                    </div>
                                )}
                                <button
                                    type="button"
                                    className="ev-theme-toggle"
                                    aria-label={themeMode === "dark" ? msgStr("evSwitchToLight") : msgStr("evSwitchToDark")}
                                    onClick={() => setThemeMode(m => (m === "dark" ? "light" : "dark"))}
                                >
                                    <ThemeIcon mode={themeMode} />
                                </button>
                            </div>
                        </div>

                        {(() => {
                            const node = !(
                                kcContext.auth !== undefined &&
                                kcContext.auth.showUsername &&
                                !kcContext.auth.showResetCredentials
                            ) ? (
                                <h1 id="kc-page-title">{headerNode}</h1>
                            ) : (
                                <div id="kc-username" className={kcClsx("kcFormGroupClass")}>
                                    <label id="kc-attempted-username">
                                        {kcContext.auth.attemptedUsername}
                                    </label>
                                    <a
                                        id="reset-login"
                                        href={kcContext.url.loginRestartFlowUrl}
                                        aria-label={msgStr("restartLoginTooltip")}
                                    >
                                        <div className="kc-login-tooltip">
                                            <i className={kcClsx("kcResetFlowIcon")}></i>
                                            <span className="kc-tooltip-text">
                                                {msg("restartLoginTooltip")}
                                            </span>
                                        </div>
                                    </a>
                                </div>
                            );

                            if (displayRequiredFields) {
                                return (
                                    <div className={kcClsx("kcContentWrapperClass")}>
                                        <div className={clsx(kcClsx("kcLabelWrapperClass"), "subtitle")}>
                                            <span className="subtitle">
                                                <span className="required">*</span>
                                                {msg("requiredFields")}
                                            </span>
                                        </div>
                                        <div className="ev-required-title">{node}</div>
                                    </div>
                                );
                            }

                            return node;
                        })()}
                    </header>
                    <div id="kc-content">
                        <div id="kc-content-wrapper">
                            {/* App-initiated actions should not see warning messages about the need to complete the action during login. */}
                            {displayMessage &&
                                kcContext.message !== undefined &&
                                (kcContext.message.type !== "warning" ||
                                    !kcContext.isAppInitiatedAction) && (
                                    <div
                                        className={clsx(
                                            `alert-${kcContext.message.type}`,
                                            kcClsx("kcAlertClass"),
                                            `pf-m-${kcContext.message?.type === "error" ? "danger" : kcContext.message.type}`
                                        )}
                                    >
                                        <div className="pf-c-alert__icon">
                                            {kcContext.message.type === "success" && (
                                                <span className={kcClsx("kcFeedbackSuccessIcon")}></span>
                                            )}
                                            {kcContext.message.type === "warning" && (
                                                <span className={kcClsx("kcFeedbackWarningIcon")}></span>
                                            )}
                                            {kcContext.message.type === "error" && (
                                                <span className={kcClsx("kcFeedbackErrorIcon")}></span>
                                            )}
                                            {kcContext.message.type === "info" && (
                                                <span className={kcClsx("kcFeedbackInfoIcon")}></span>
                                            )}
                                        </div>
                                        <span
                                            className={kcClsx("kcAlertTitleClass")}
                                            dangerouslySetInnerHTML={{
                                                __html: kcSanitize(kcContext.message.summary)
                                            }}
                                        />
                                    </div>
                                )}
                            {children}
                            {kcContext.auth !== undefined && kcContext.auth.showTryAnotherWayLink && (
                                <form
                                    id="kc-select-try-another-way-form"
                                    action={kcContext.url.loginAction}
                                    method="post"
                                >
                                    <div className={kcClsx("kcFormGroupClass")}>
                                        <input type="hidden" name="tryAnotherWay" value="on" />
                                        <a
                                            href="#"
                                            id="try-another-way"
                                            onClick={event => {
                                                event.preventDefault();
                                                document.forms[
                                                    "kc-select-try-another-way-form" as never
                                                ].requestSubmit();

                                                return false;
                                            }}
                                        >
                                            {msg("doTryAnotherWay")}
                                        </a>
                                    </div>
                                </form>
                            )}
                            {socialProvidersNode}
                            {displayInfo && (
                                <div id="kc-info" className={kcClsx("kcSignUpClass")}>
                                    <div id="kc-info-wrapper" className={kcClsx("kcInfoAreaWrapperClass")}>
                                        {infoNode}
                                    </div>
                                </div>
                            )}
                        </div>
                    </div>
                </div>
            </main>
        </div>
    );
}
