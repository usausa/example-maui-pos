SELECT
    *
FROM
    Staff
WHERE
    1 = 1
/*% if (IsNotNull(storeId)) { */
    AND (StoreId = /*@ storeId */'' OR StoreId IS NULL)
/*% } */
/*% if (IsNotNull(updatedSince)) { */
    AND UpdatedAt > /*@ updatedSince */''
/*% } */
/*% if (!includeDeleted) { */
    AND IsDeleted = 0
/*% } */
ORDER BY
/*% if (IsNotNull(updatedSince)) { */
    UpdatedAt,
    Id
/*% } else if (desc) { */
    /*# sort */Code DESC,
    Code DESC
/*% } else { */
    /*# sort */Code,
    Code
/*% } */
LIMIT
    /*@ limit */20
OFFSET
    /*@ offset */0
