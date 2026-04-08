using SV22T1020425.Models.Sales;

public static class EnumExtensions
{
    public static string ToDisplayName(this OrderStatusEnum status)
    {
        return status switch
        {
            OrderStatusEnum.New => "Đang chờ duyệt",
            OrderStatusEnum.Accepted => "Đã duyệt",
            OrderStatusEnum.Shipping => "Đang giao",
            OrderStatusEnum.Completed => "Hoàn tất",
            OrderStatusEnum.Cancelled => "Đã hủy",
            OrderStatusEnum.Rejected => "Bị từ chối",
            _ => ""
        };
    }
    public static string ToBadgeClass(this OrderStatusEnum status)
    {
        return status switch
        {
            OrderStatusEnum.New => "bg-warning text-dark",     // vàng
            OrderStatusEnum.Accepted => "bg-primary",          // xanh dương
            OrderStatusEnum.Shipping => "bg-info text-dark",   // xanh nhạt
            OrderStatusEnum.Completed => "bg-success",         // xanh lá
            OrderStatusEnum.Cancelled => "bg-danger",          // đỏ
            OrderStatusEnum.Rejected => "bg-dark",             // đen
            _ => "bg-secondary"
        };
    }
}