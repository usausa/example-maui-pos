SELECT
    i.*
FROM
    InventoryLevels i
JOIN Products p ON
    p.Id = i.ProductId
WHERE
    1 = 1
/*% if (IsNotNull(storeId)) { */
    AND i.StoreId = /*@ storeId */''
/*% } */
/*% if (IsNotNull(productId)) { */
    AND i.ProductId = /*@ productId */''
/*% } */
/*% if (IsNotNull(categoryId)) { */
    AND p.CategoryId = /*@ categoryId */''
/*% } */
/*% if (negativeOnly) { */
    AND i.Quantity < 0
/*% } */
/*% if (IsNotNull(updatedSince)) { */
    AND i.UpdatedAt > /*@ updatedSince */''
/*% } */
ORDER BY
/*% if (IsNotNull(updatedSince)) { */
    i.UpdatedAt,
    i.StoreId,
    i.ProductId
/*% } else { */
    p.Code,
    i.StoreId
/*% } */
LIMIT
    /*@ limit */20
OFFSET
    /*@ offset */0
