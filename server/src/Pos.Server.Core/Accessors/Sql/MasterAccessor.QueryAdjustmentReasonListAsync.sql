SELECT
    *
FROM
    AdjustmentReasons
WHERE
    1 = 1
/*% if (IsNotNull(updatedSince)) { */
    AND UpdatedAt > /*@ updatedSince */''
/*% } */
/*% if (!includeDeleted) { */
    AND IsDeleted = 0
/*% } */
ORDER BY
    SortOrder,
    Code
