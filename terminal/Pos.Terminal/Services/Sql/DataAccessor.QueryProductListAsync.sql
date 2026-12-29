SELECT
    *
FROM
    Products
WHERE
    IsActive = 1
    AND IsDeleted = 0
/*% if (IsNotNull(categoryIds)) { */
    AND CategoryId IN /*@ categoryIds */('')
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
ORDER BY
    Code
LIMIT
    /*@ limit */50
