/* Team_92.sql: helpers added by the team. Run AFTER the given database script and seed_data.sql.
   The database must be called LocalDeliveryMarketplace_Team_92 (same name as in appsettings.json).
   Safe to run again: every helper uses CREATE OR ALTER. */
USE LocalDeliveryMarketplace_Team_92;
GO
/* Helpers of Student 5 (customer browsing, orders and feedback).
   Run AFTER the given database script and seed_data.sql. Read-only: no business logic is rewritten here. */

-- Does this order belong to this customer? (Cancel_Order and Reorder have no customer parameter, so the website checks first.)
CREATE OR ALTER FUNCTION h_S5_OwnsOrder (@customer_id INT, @order_id INT)
RETURNS BIT
AS
BEGIN
    RETURN CASE WHEN EXISTS (SELECT 1 FROM Orders o JOIN Cart c ON c.cart_id = o.cart_id
                             WHERE o.order_id = @order_id AND c.customer_id = @customer_id)
                THEN 1 ELSE 0 END;
END;
GO

-- Does this order part belong to this customer? (Submit_Feedback and Rate_Rider have no customer parameter.)
CREATE OR ALTER FUNCTION h_S5_OwnsSuborder (@customer_id INT, @suborder_id INT)
RETURNS BIT
AS
BEGIN
    RETURN CASE WHEN EXISTS (SELECT 1 FROM SubOrder s JOIN Orders o ON o.order_id = s.order_id
                             JOIN Cart c ON c.cart_id = o.cart_id
                             WHERE s.suborder_id = @suborder_id AND c.customer_id = @customer_id)
                THEN 1 ELSE 0 END;
END;
GO

-- Product categories that can be browsed (available products of Active businesses).
CREATE OR ALTER VIEW h_S5_ProductCategories
AS
SELECT DISTINCT p.category
FROM Product p JOIN Business b ON b.business_id = p.business_id
WHERE p.is_available = 1 AND b.status = 'Active';
GO

-- My favorite businesses (the given My_Favorites lists products only).
CREATE OR ALTER FUNCTION h_S5_MyFavoriteBusinesses (@customer_id INT)
RETURNS TABLE
AS
RETURN
(
    SELECT b.business_id, b.name AS business_name, z.zone_name, b.status
    FROM Favorite_Business fb
    JOIN Business b ON b.business_id = fb.business_id
    JOIN Zone z ON z.zone_id = b.zone_id
    WHERE fb.customer_id = @customer_id
);
GO

-- What Cancel_Order would give back: what was paid and not refunded yet, and how it is returned (cash was never collected).
CREATE OR ALTER FUNCTION h_S5_RefundPreview (@order_id INT)
RETURNS TABLE
AS
RETURN
(
    SELECT p.method AS payment_method,
           p.amount - p.refunded_amount AS refundable_amount,
           CASE WHEN p.method = 'Cash' THEN 0 ELSE p.amount - p.refunded_amount END AS returned_to_wallet
    FROM Payment p
    WHERE p.order_id = @order_id
);
GO
