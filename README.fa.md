# Shopping و Agent Tool Calling در RP.RAG

این نسخه شامل موجودیت‌ها و EF Core configurationهای سبد خرید و Bookmark، سرویس Application مشترک برای UI و Agent، صفحه‌های UI و اتصال Agent به API بیرونی OpenAI-compatible است.

## مدل داده

- `ShoppingCart`: یک سبد پایدار برای هر کاربر احراز هویت‌شده.
- `ShoppingCartItem`: هر محصول فقط یک ردیف در هر سبد دارد؛ افزودن مجدد تعداد همان ردیف را افزایش می‌دهد.
- `ProductBookmark`: Bookmark مستقل از سبد خرید و Conversation است.

`UserId` در schema ابزارهای Agent وجود ندارد. شناسه کاربر فقط از `ClaimsPrincipal` معتبر سمت سرور استخراج می‌شود. UI و Agent از `IShoppingService` یکسان استفاده می‌کنند.

## رفتار سبد خرید

- محصول باید فعال باشد.
- موجودی هنگام افزودن یا تغییر تعداد بررسی می‌شود.
- تعداد هر ردیف بین ۱ تا ۹۹ است.
- افزودن به سبد موجودی را رزرو یا کم نمی‌کند.
- `UnitPrice` قیمت زمان افزودن را نگه می‌دارد؛ قیمت و موجودی باید در زمان ایجاد سفارش دوباره بررسی شوند.
- در این نسخه پرداخت و ثبت سفارش وجود ندارد.

## UI

- `/cart`: مشاهده، تغییر تعداد و حذف اقلام.
- `/bookmarks`: مشاهده و حذف Bookmarkها و افزودن آن‌ها به سبد.
- صفحه Search و کارت‌های محصول Chat دکمه افزودن به سبد و Bookmark دارند.

## Agent tools

ابزارهای `get_cart`, `add_to_cart`, `set_cart_quantity`, `remove_from_cart`, `get_bookmarks`, `bookmark_product` و `remove_bookmark` در Agent ثبت شده‌اند. جزئیات API، محدودیت‌ها و پیکربندی در `docs/Agent-Tool-Calling.fa.md` آمده است.

## دیتابیس

اسکریپت PostgreSQL در `migrations/20261215_AddShoppingCartAndBookmarks.sql` قرار دارد. آن را یک بار روی همان دیتابیس متصل به `RpRagDbContext` اجرا کنید یا migration معادل EF Core تولید کنید.

## محدودیت‌های بسته

Snapshot مبنا `Program.cs` و فایل Solution نداشت؛ در نتیجه Composition Root و build کل solution قابل تأیید نبود. .NET SDK نیز در محیط تولید بسته در دسترس نبود و build/test اجرا نشده است. جزئیات این محدودیت‌ها در `docs/Agent-Tool-Calling.fa.md` ثبت شده است.
