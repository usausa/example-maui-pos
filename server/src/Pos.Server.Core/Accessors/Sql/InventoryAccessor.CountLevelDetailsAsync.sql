SELECT
    COUNT(*)
FROM
    InventoryLevels i
JOIN Products p ON
    p.Id = i.ProductId
WHERE
    1 = 1
/*% if (IsNotNull(storeId)) { */
    AND i.StoreId = /*@ storeId */''
/*% } */
/*% if (IsNotNull(categoryId)) { */
    AND p.CategoryId = /*@ categoryId */''
/*% } */
/*% if (IsNotNull(keyword)) { */
    AND (
        p.Code LIKE /*@ keyword */'' ESCAPE '\'
        OR p.Name LIKE /*@ keyword */'' ESCAPE '\'
        OR p.Kana LIKE /*@ keyword */'' ESCAPE '\'
        OR p.Barcode LIKE /*@ keyword */'' ESCAPE '\'
    )
/*% } */
/*% if (negativeOnly) { */
    AND i.Quantity < 0
/*% } */
