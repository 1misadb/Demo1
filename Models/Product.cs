using System;
using System.Collections.Generic;

namespace Demo1.Models;

public partial class Product
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public int CategoryId { get; set; }

    public int ManufacturerId { get; set; }

    public int SupplierId { get; set; }

    public decimal Price { get; set; }

    public decimal Discount { get; set; }

    public int StockQuantity { get; set; }
    public decimal FinalPrice => Price * (1 - Discount / 100m);

    public string ImagePath { get; set; } = null!;

    public virtual Category Category { get; set; } = null!;

    public virtual Manufacturer Manufacturer { get; set; } = null!;

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual Supplier Supplier { get; set; } = null!;
}
