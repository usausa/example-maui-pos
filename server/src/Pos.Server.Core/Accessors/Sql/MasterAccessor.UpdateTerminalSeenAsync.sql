UPDATE
    Terminals
SET
/*% if (IsNotNull(appVersion)) { */
    AppVersion = /*@ appVersion */'',
/*% } */
    LastSeenAt = /*@ seenAt */''
WHERE
    Id = /*@ id */''
