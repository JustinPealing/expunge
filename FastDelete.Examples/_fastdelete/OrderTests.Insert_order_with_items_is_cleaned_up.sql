-- FastDelete v1
-- Test: OrderTests.Insert_order_with_items_is_cleaned_up

DELETE FROM [dbo].[OrderItems];
DELETE FROM [dbo].[Orders];
DELETE FROM [dbo].[Customers];