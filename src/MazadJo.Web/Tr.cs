using System.Globalization;
namespace MazadJo.Web;

public static class Tr
{
    static readonly Dictionary<string, string> Ar = """
Name|الاسم
The seller and admins can see your name, email and phone when you bid.|يمكن للبائع والمشرفين رؤية اسمك وبريدك وهاتفك عند المزايدة.
My dashboard|لوحتي
Manage listings|إدارة العقارات
Sign out|تسجيل الخروج
Sign in|تسجيل الدخول
Register|إنشاء حساب
Time is up. Refresh for status.|انتهى الوقت. حدّث الصفحة لمعرفة الحالة.
Bid on property, live|زايد على العقارات مباشرة
Search city, address or title|ابحث بالمدينة أو العنوان أو الاسم
Search|بحث
Live now|مباشر الآن
Ending soon|ينتهي قريباً
Upcoming|قادم
Live|مباشر
Draft|مسودة
Sold|مباع
ReserveNotMet|لم يبلغ الحد الأدنى
House|منزل
Apartment|شقة
Land|أرض
Commercial|تجاري
Amman|عمّان
Auctions shown:|عدد المزادات:
Clear filters|مسح التصفية
Bids:|المزايدات:
Bids|المزايدات
Ends in|ينتهي خلال
Starts in|يبدأ خلال
No auctions match. Clear the search to see all listings.|لا توجد مزادات مطابقة. امسح البحث لعرض الكل.
Type|النوع
Bedrooms|غرف النوم
Bathrooms|الحمامات
Sq ft|قدم مربع
Bid history|سجل المزايدات
Bidder|مزايد
Amount|المبلغ
Time|الوقت
Winning|أنت المتصدر
Outbid|تمت المزايدة عليك
Top bid|أعلى مزايدة
Add to watchlist|أضف إلى المفضلة
Remove from watchlist|إزالة من المفضلة
Your bid|مزايدتك
Minimum|الحد الأدنى
Place bid|قدّم المزايدة
Sign in with a buyer account to bid.|سجّل الدخول بحساب مشترٍ للمزايدة.
Bid placed.|تم تقديم المزايدة.
Bid failed. Refresh and try again.|فشلت المزايدة. حدّث الصفحة وحاول مجدداً.
Active bids|المزايدات النشطة
Watchlist|المفضلة
Won auctions|المزادات الرابحة
Nothing here yet.|لا يوجد شيء بعد.
Browse auctions|تصفح المزادات
Listings|العقارات
New listing|إضافة عقار
Live auctions|المزادات المباشرة
Total bid volume|إجمالي المزايدات
Active bidders|المزايدون النشطون
Conversion rate|نسبة البيع
Bids per day, last 14 days (UTC)|المزايدات اليومية لآخر 14 يوماً
Reserve|الحد الأدنى للبيع
Edit|تعديل
Approve|اعتماد
Listing details|تفاصيل العقار
Title|العنوان الرئيسي
Description|الوصف
Address|العنوان
City|المدينة
PropertyType|نوع العقار
AreaSqFt|المساحة (قدم مربع)
StartingPrice|سعر البداية
ReservePrice|الحد الأدنى للبيع
MinBidIncrement|أقل زيادة
Start (UTC)|البداية (UTC)
End (UTC)|النهاية (UTC)
Property photos|صور العقار
Up to 8 photos, 5 MB each. The first is the cover. New uploads replace the current photos.|حتى 8 صور، 5 ميغابايت لكل منها. الأولى هي الغلاف، والصور الجديدة تستبدل الحالية.
Save and publish|حفظ ونشر
Create account|إنشاء حساب
Create an account|إنشاء حساب جديد
Full name|الاسم الكامل
Email|البريد الإلكتروني
Phone|الهاتف
Password|كلمة المرور
Confirm password|تأكيد كلمة المرور
At least 6 characters, with upper and lower case letters, a number and a symbol.|6 أحرف على الأقل، تشمل حرفاً كبيراً وصغيراً ورقماً ورمزاً.
Seller|بائع
Buyer|مشترٍ
Choose Seller, Buyer or both.|اختر بائعاً أو مشترياً أو كليهما.
Email or password is incorrect.|البريد الإلكتروني أو كلمة المرور غير صحيحة.
This auction is not open for bidding.|المزاد غير متاح للمزايدة.
You can't bid on your own property.|لا يمكنك المزايدة على عقارك.
Someone bid just before you. Check the new price and try again.|سبقك مزايد آخر. تحقق من السعر الجديد وحاول مجدداً.
Viewing by appointment. Sold as seen at auction.|المعاينة بموعد مسبق. يباع بحالته في المزاد.
Abdoun Family Villa|فيلا عائلية في عبدون
Sweifieh Modern Apartment|شقة حديثة في الصويفية
Jabal Amman Heritage House|بيت تراثي في جبل عمّان
Shmeisani Office Floor|طابق مكاتب في الشميساني
Dabouq Building Plot|قطعة أرض في دابوق
Abdali Sky Apartment|شقة مطلة في العبدلي
Deir Ghbar Residence|مسكن في دير غبار
Khalda Retail Showroom|معرض تجاري في خلدا
""".Split('\n', StringSplitOptions.TrimEntries).Select(l => l.Split('|')).ToDictionary(p => p[0], p => p[1]);

    public static bool IsArabic => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
    public static string Arabic(string text) => Ar.GetValueOrDefault(text, text);
    // Text with no translation, such as user-entered listings, is shown as written.
    public static string T(string text) =>
        !IsArabic ? text
        : text.StartsWith("Bid at least ") ? "أقل مزايدة مقبولة " + text[13..].TrimEnd('.')
        : Arabic(text);
}
