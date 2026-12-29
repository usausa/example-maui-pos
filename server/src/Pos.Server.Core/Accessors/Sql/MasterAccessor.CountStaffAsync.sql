SELECT
    COUNT(*)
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
