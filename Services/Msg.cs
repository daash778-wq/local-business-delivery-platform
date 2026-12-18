namespace LocalDelivery.Services;

/// <summary>Turns a Milestone 2 return code into a message in the user's words (Table 3.1). Never shows a raw code or SQL error.</summary>
public static class Msg
{
    private static readonly Dictionary<int, string> Generic = new()
    {
        [-1] = "Some of the information is not valid. Check the fields and try again.",
        [-2] = "This already exists. Choose a different value.",
        [-3] = "You are not allowed to do this.",
        [-4] = "This cannot be done because of its current status.",
        [-5] = "This business does not deliver to your active address. Change your active address or choose another business.",
        [-6] = "You can order at most 10 of one product. Lower the quantity.",
        [-7] = "The payment cannot be made. Choose another payment method.",
        [-8] = "No rider is available in your zone right now. Try again in a few minutes.",
        [-9] = "There is nothing to process. Add something first.",
        [-99] = "Something went wrong on our side. Please try again in a moment."
    };

    private static readonly Dictionary<string, string> Specific = new()
    {
        ["Register:-1"] = "Please fill every required field. The phone must be exactly 11 digits and the birth date cannot be in the future.",
        ["Register:-2"] = "This username or email is already registered. Choose another one, or log in.",
        ["RegisterRider:-1"] = "Please fill every field, choose a zone, and enter an 11-digit phone.",
        ["RegisterRider:-2"] = "This username, email, plate number or license number is already registered. Check them and try again.",
        ["CreateAdmin:-1"] = "Check the form: a Zone Admin needs a zone, a Super Admin must have no zone, and the phone must be 11 digits.",
        ["CreateAdmin:-2"] = "This username or email is already used. Choose another one.",
        ["CreateAdmin:-3"] = "Only a Super Admin can create admins.",
        ["AssignZone:-1"] = "Choose a Zone Admin and an existing zone.",
        ["AssignZone:-3"] = "Only a Super Admin can assign zones.",
        ["Approve:-1"] = "This business does not exist anymore.",
        ["Approve:-3"] = "You can only manage businesses of your own zone.",
        ["Approve:-4"] = "This business is no longer waiting for approval.",
        ["Suspend:-1"] = "Write a reason for the suspension.",
        ["Suspend:-3"] = "You can only suspend businesses of your own zone.",
        ["Suspend:-4"] = "Only an Active business can be suspended.",
        ["Reinstate:-3"] = "Only a Super Admin can reinstate a business.",
        ["Reinstate:-4"] = "Only a Suspended business can be reinstated.",
        ["Voucher:-1"] = "The voucher is not valid. Check the code, the amount (a percentage must be 1 to 100) and that the expiry date is today or later.",
        ["Voucher:-2"] = "This promo code already exists. Choose another code.",
        ["Voucher:-3"] = "A voucher cannot be issued to a blacklisted customer.",
        ["Blacklist:-1"] = "Choose a customer and write the reason.",
        ["Blacklist:-3"] = "You can only blacklist customers whose address is in your zone.",
        ["Blacklist:-4"] = "This customer is already blacklisted.",
        ["Lift:-3"] = "Only the admin who blacklisted this customer can lift the blacklist.",
        ["Lift:-4"] = "This customer is not blacklisted.",
        ["CreateZone:-1"] = "Enter a zone name and a delivery fee of 0 or more.",
        ["CreateZone:-2"] = "A zone with this name already exists. Choose another name.",
        ["CreateZone:-3"] = "Only a Super Admin can create zones.",
        ["ZoneFee:-1"] = "Enter a delivery fee of 0 or more.",
        ["ZoneFee:-3"] = "Only a Super Admin can change a delivery fee.",
        ["RegBusiness:-1"] = "Check the form: name, zone, hours, a positive delivery time, an 11-digit phone, and the details of the business type.",
        ["RegBusiness:-2"] = "You already have a business that is Pending, Active or Suspended. Only a Rejected business can be registered again.",
        ["UpdateBusiness:-1"] = "Check the phone: it must be 11 digits.",
        ["UpdateBusiness:-2"] = "This phone number is already saved for your business.",
        ["Product:-1"] = "Enter a name, a category and a price above 0. A discount cannot be more than half of the price.",
        ["Product:-3"] = "This product does not belong to your business.",
        ["Product:-4"] = "Your business is suspended, so products cannot be changed now.",
        ["Toggle:-4"] = "Your business is suspended, so products cannot be reactivated now.",
        ["Promo:-1"] = "The discount must be between 0 and 50% of the price. Enter a smaller amount.",
        ["PickedUp:-4"] = "This delivery is not waiting for pickup. Refresh the page.",
        ["Delivered:-4"] = "Mark the delivery as picked up first.",
        ["Address:-1"] = "Enter a description and choose a zone.",
        ["Address:-3"] = "This address is not yours.",
        ["Address:-4"] = "This address is used by a cart or an order, so it cannot be changed or deleted now.",
        ["ActiveAddress:-3"] = "This address is not yours.",
        ["Card:-1"] = "The card number must be 16 digits, the holder name is required, and the card must not be expired.",
        ["Card:-2"] = "This card is already saved.",
        ["Cart:-1"] = "Add an address first, then create a cart.",
        ["Cart:-2"] = "You already have an active cart for this address.",
        ["Cart:-3"] = "Your account is blacklisted, so you cannot create a cart. Contact support.",
        ["AddToCart:-1"] = "Choose a product and a quantity of at least 1.",
        ["AddToCart:-4"] = "This product is not available now (the product is off, the business is closed or suspended), or your cart does not match your active address.",
        ["AddToCart:-5"] = "This business does not deliver to your active address. Change your active address or choose another business.",
        ["AddToCart:-6"] = "You can order at most 10 of one product. Lower the quantity.",
        ["Remove:-4"] = "This cart cannot be changed anymore. Refresh the page.",
        ["Checkout:-1"] = "Choose a payment method. If you chose a voucher, it may have expired.",
        ["Checkout:-3"] = "Your account is blacklisted, or the voucher is not yours, so you cannot check out. Contact support.",
        ["Checkout:-4"] = "Something in your cart is not available now: a product is off, a business is closed or suspended, or the voucher was already used. Remove it and try again.",
        ["Checkout:-5"] = "A business in your cart does not deliver to your active address. Remove it or change your active address.",
        ["Checkout:-7"] = "The payment cannot be made. Choose a saved card that is not expired, or Cash.",
        ["Checkout:Wallet:-7"] = "Your wallet balance is not enough. Choose Cash or Card.",
        ["Checkout:Card:-7"] = "Choose a saved card that is not expired, or pay with Cash.",
        ["Checkout:-8"] = "No rider is available in your zone right now. Try again in a few minutes.",
        ["Checkout:-9"] = "Your cart is empty. Add products before checking out.",
        ["Cancel:-1"] = "This order does not exist.",
        ["Cancel:-4"] = "This order cannot be cancelled because a part of it was already picked up, or it is already cancelled.",
        ["Reorder:-1"] = "This order does not exist.",
        ["Reorder:-2"] = "You already have an active cart at that address. Check it out or empty it first.",
        ["Reorder:-3"] = "You cannot reorder with this account or address.",
        ["Reorder:-5"] = "That address is in a different zone than the original order. Choose an address in the same zone.",
        ["Reorder:-9"] = "None of the products of this order can be ordered now (unavailable, or the business is closed or suspended).",
        ["Feedback:-1"] = "Write a headline and choose a rating from 1 to 5.",
        ["Feedback:-2"] = "You already left feedback for this part of the order.",
        ["Feedback:-4"] = "You can leave feedback only after this part was delivered.",
        ["RateRider:-1"] = "Choose a rating from 1 to 5.",
        ["RateRider:-2"] = "You already rated the rider of this delivery.",
        ["RateRider:-4"] = "You can rate the rider only after the delivery is done.",
        ["Favorite:-1"] = "This item does not exist anymore."
    };

    public static string For(int rc, string action)
    {
        if (Specific.TryGetValue($"{action}:{rc}", out var m)) return m;
        var baseAction = action.Split(':')[0];
        if (Specific.TryGetValue($"{baseAction}:{rc}", out m)) return m;
        return Generic.TryGetValue(rc, out m) ? m : Generic[-99];
    }
}
