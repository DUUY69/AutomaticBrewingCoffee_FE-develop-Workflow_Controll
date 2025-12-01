using AutomaticBrewingCoffee.Repository.Interfaces;

namespace Services.Utils;

public static class OrderCodeHelper
{
    // Múi giờ VN
    private static readonly TimeZoneInfo VnTz =
        TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");

    /// <summary>
    /// Lấy số thứ tự trong ngày theo kiosk từ database (dùng COUNT hoặc sequence).
    /// Key pattern: order:seq:{ORG}:{STORE}:{KIOSK}:{yyyyMMdd} (giờ VN)
    /// </summary>
    public static async Task<long> NextSequenceAsync(
        IUnitOfWork unitOfWork,
        string orgCode,
        string storeCode,
        string kioskId,
        DateTime? nowUtc = null)
    {
        if (unitOfWork is null) throw new ArgumentNullException(nameof(unitOfWork));

        var nowVn = TimeZoneInfo.ConvertTimeFromUtc(nowUtc ?? DateTime.UtcNow, VnTz);
        var dateKey = nowVn.ToString("yyyyMMdd");

        var oc = StringHelper.Sanitize(orgCode);
        var sc = StringHelper.Sanitize(storeCode);
        var kc = StringHelper.Sanitize(kioskId);

        // Count orders created today for this kiosk/store/org combination
        var startOfDay = new DateTime(nowVn.Year, nowVn.Month, nowVn.Day, 0, 0, 0, DateTimeKind.Utc);
        var endOfDay = startOfDay.AddDays(1);

        var orders = await unitOfWork.GetRepository<AutomaticBrewingCoffee.Domain.Models.Order>()
            .GetListAsync(predicate: x =>
                x.KioskId == kioskId &&
                x.StoreId == storeCode &&
                x.OrganizationId != null &&
                x.CreatedDate >= startOfDay &&
                x.CreatedDate < endOfDay);
        
        var ordersToday = orders.Count;

        // Return next sequence number (1-based)
        return ordersToday + 1;
    }

    /// <summary>
    /// Sinh mã đơn dạng: YYMMDD{ORG}{SEQ}{GUID} (giờ VN)
    /// Ví dụ: 250103ABC001234ABCD1234
    /// </summary>
    public static async Task<string> GenerateOrderCodeAsync(
        IUnitOfWork unitOfWork,
        string orgCode,
        string storeCode,
        string kioskId,
        DateTime? nowUtc = null)
    {
        var nowVn = TimeZoneInfo.ConvertTimeFromUtc(nowUtc ?? DateTime.UtcNow, VnTz);

        try
        {
            var seq = await NextSequenceAsync(unitOfWork, orgCode, storeCode, kioskId, nowUtc);
            return
                $"{nowVn:yyMMdd}{StringHelper.Sanitize(orgCode)}{seq:0000}{GuidUtil.ShortenGuid(Guid.NewGuid())}";
        }
        catch (Exception e)
        {
            // Fallback: use GUID-based approach if database query fails
            return
                $"{nowVn:yyMMdd}{StringHelper.Sanitize(orgCode)}{GuidUtil.ShortenGuid(Guid.NewGuid())}";
        }
    }
}
