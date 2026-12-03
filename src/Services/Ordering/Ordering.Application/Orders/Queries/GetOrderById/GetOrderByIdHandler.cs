namespace Ordering.Application.Orders.Queries.GetOrderById;

public class GetOrderByIdHandler(IApplicationDbContext dbContext)
    : IQueryHandler<GetOrderByIdQuery, GetOrderByIdResult>
{
    public async Task<GetOrderByIdResult> Handle(
        GetOrderByIdQuery query,
        CancellationToken cancellationToken)
    {
        var order = await dbContext.Orders
            .Include(o => o.OrderItems)
            .AsNoTracking()
            .SingleOrDefaultAsync(o => o.Id == OrderId.Of(query.OrderId), cancellationToken);

        if (order is null)
            throw new OrderNotFoundException(query.OrderId);

        return new GetOrderByIdResult(order.ToOrderDto());
    }
}
