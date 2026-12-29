SELECT
    *
FROM
    Categories
WHERE
    1 = 1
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
    /*# sort */SortOrder DESC,
    Code DESC
/*% } else { */
    /*# sort */SortOrder,
    Code
/*% } */
LIMIT
    /*@ limit */20
OFFSET
    /*@ offset */0
