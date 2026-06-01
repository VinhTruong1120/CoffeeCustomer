using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ban_Caffee.Models.ViewModel
{
    public class CheckoutViewModel
    {
        public string? ReceiverName { get; set; }
        public string? ReceiverPhone { get; set; }
        public string? ReceiverAddress { get; set; }
        public string? Note { get; set; }
        public List<CartItem> CartItems { get; set; } = new List<CartItem>();
        public decimal GrandTotal { get; set; }
    }
}