using Microsoft.EntityFrameworkCore;

public class OrderService :IOrderService
{
    private readonly IOrderRepository _orderRepository;
    private readonly ICartRepository _cartRepository;
    private readonly AppDbContext _context;
    
    public OrderService(IOrderRepository orderRepository,
    ICartRepository cartRepository, 
    AppDbContext context)
    {
        _orderRepository = orderRepository;
        _cartRepository = cartRepository;
        _context = context;
    }
    //Order Api ---> all things should belong to transacation 
    // transaction means all db operations should be execute successsfully ,
    // //if even one db operation fail then all things should be roll back
    // BIG DESIGN RULE
    //Transactions should be handled in Service Layer, not Repository
    public async Task<int> AddOrder(OrderDto orderDto)
    {
        //step 1 Check cart Items
        var cart = await _context.Carts.Include(c => c.CartItems)
                                        .ThenInclude(c=>c.Product)
                                        .FirstOrDefaultAsync(c => c.Id == orderDto.CartId && c.UserId == orderDto.UserId);

       
            //step2 Cart is empty or not
            if (cart == null || !cart.CartItems.Any())
            {
                throw new BadRequestException("Cart is empty");
            }
            //step 3 copy cart item into order item

            var orderItems = cart.CartItems.Select(ci => new OrderItem
            {
                ProductId = ci.ProductId,
                Quantity = ci.Quantity,
                UnitPrice = ci.Product.Price
            }).ToList();
            //step 4 --create Orderrrr
            var order = new Order
            {
                UserId = orderDto.UserId,
                CreatedAt = DateTime.UtcNow,
                Status = OrderStatus.Pending,
                TotalAmount = orderItems.Sum(i=>i.UnitPrice * i.Quantity),
                OrderItems = orderItems
            };

            await _context.Orders.AddAsync(order);

            //Clear the cartitems
            _context.CartItems.RemoveRange(cart.CartItems);
            try
            {

                //do all changes into db
                await _context.SaveChangesAsync();
                //Transcation is committed
            }
            catch (Exception ex)
            {
                throw new ConflictException("This cart was already processed. Please check your orders.");
            }

        // return order;
        return order.Id;

    }

    public async Task<List<OrderResponseDto>> GetOrderByUserId(string userId)
    {
        var orders = await _context.Orders
            .Include(o => o.OrderItems)
            .ThenInclude(oi => oi.Product)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        return orders.Select(order => new OrderResponseDto
        {
            Id = order.Id,
            CreatedAt = order.CreatedAt,
            Status = order.Status.ToString(),
            TotalAmount = order.TotalAmount,

            OrderItems = order.OrderItems.Select(item =>
                new OrderItemResponseDto
                {
                    ProductId = item.ProductId,
                    ProductName = item.Product.Name,
                    // Price = item.Product.Price,
                    Price = item.UnitPrice,
                    ImageUrl = item.Product.ImageUrl,
                    Quantity = item.Quantity
                }).ToList()

        }).ToList();
    }
    public async Task<OrderResponseDto> GetOrderDetailById(int orderId,string userId)
    {
        
        var order = await _context.Orders.Include(o => o.OrderItems)
        .ThenInclude(oi => oi.Product)
        .FirstOrDefaultAsync(o=>o.Id == orderId && o.UserId == userId);
        if (order == null)
        {
            throw new KeyNotFoundException(
                "Order does not exist."
            );
        }

        return   new OrderResponseDto
        {
             Id = order.Id,
            CreatedAt = order.CreatedAt,
            Status = order.Status.ToString(),
            TotalAmount = order.TotalAmount,

            OrderItems = order.OrderItems.Select(item =>
                new OrderItemResponseDto
                {
                    ProductId = item.ProductId,
                    ProductName = item.Product.Name,
                    // Price = item.Product.Price,
                    Price = item.UnitPrice,
                    ImageUrl = item.Product.ImageUrl,
                    Quantity = item.Quantity
                }).ToList()

        };

    }
}