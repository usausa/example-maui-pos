SELECT
    *
FROM
    Products
WHERE
    1 = 1
/*% if (IsNotNull(categoryId)) { */
    AND CategoryId = /*@ categoryId */''
/*% } */
/*% if (IsNotNull(keyword)) { */
    AND (
        Code LIKE /*@ keyword */'' ESCAPE '\'
        OR Barcode LIKE /*@ keyword */'' ESCAPE '\'
        OR Name LIKE /*@ keyword */'' ESCAPE '\'
        OR Kana LIKE /*@ keyword */'' ESCAPE '\'
        OR ModelNo LIKE /*@ keyword */'' ESCAPE '\'
    )
/*% } */
/*% if (IsNotNull(isActive)) { */
    AND IsActive = /*@ isActive */1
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
