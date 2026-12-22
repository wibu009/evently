<#ftl output_format="plainText">
<#if ["CONFIGURE_TOTP", "UPDATE_EMAIL"]?seq_contains(action)>${msg("eventlyConfirmIntro" + action)}<#else>${msg("eventlyConfirmIntroOther")}</#if>

${msg("eventlyConfirmContinue", linkMinutes)}

${link}

${msg("eventlyConfirmNotYou")}
