# پیاده‌سازی سبد خرید، Bookmark و Agent در RP.RAG

## قابلیت‌های اضافه‌شده

- `IShoppingService` در Application؛ تمام عملیات با `ClaimsPrincipal` انجام می‌شوند و شناسه کاربر از claim معتبر `NameIdentifier` استخراج می‌شود.
- `ShoppingService` در Infrastructure؛ مدیریت سبد، تغییر تعداد، حذف کالا، فهرست Bookmarkها و افزودن/حذف Bookmark.
- اعتبارسنجی فعال بودن محصول و موجودی در سمت سرور. تعداد هر ردیف بین ۱ تا ۹۹ است.
- افزودن دوباره یک محصول، تعداد همان ردیف را افزایش می‌دهد؛ ردیف تکراری ساخته نمی‌شود.
- قیمت زمان افزودن به سبد به‌عنوان snapshot در `ShoppingCartItem.UnitPrice` نگهداری می‌شود. UI قیمت فعلی و تغییر قیمت را نشان می‌دهد.
- Agent Tool Calling کامل در مسیر OpenAI-compatible Chat Completions، با Adapter مستقل، Orchestrator محدود و allow-list ابزارها.
- صفحه‌های `/cart` و `/bookmarks`، دکمه افزودن به سبد و ذخیره در صفحه جستجو و کارت‌های محصول در Chat.
- اسکریپت SQL ساخت جداول و ایندکس‌ها در `migrations/20261215_AddShoppingCartAndBookmarks.sql`.

## ابزارهای Agent

| Tool | Arguments |
|---|---|
| `get_cart` | `{}` |
| `add_to_cart` | `productId`, `quantity` |
| `set_cart_quantity` | `productId`, `quantity` |
| `remove_from_cart` | `productId` |
| `get_bookmarks` | `{}` |
| `bookmark_product` | `productId` |
| `remove_bookmark` | `productId` |

هیچ ابزار پرداخت یا ثبت سفارش وجود ندارد. جزئیات معماری و پیکربندی در `docs/Agent-Tool-Calling.fa.md` آمده است.

## راه‌اندازی دیتابیس و DI

1. اسکریپت SQL را یک بار روی همان دیتابیس متصل به `RpRagDbContext` اجرا کنید؛ یا پس از بازگرداندن فایل‌ها به repository، migration معادل EF Core تولید کنید.
2. `DependencyInjection.AddInfrastructure` سرویس‌های سبد خرید، ابزارها و Agent را ثبت می‌کند.
3. Web باید در Composition Root خود `AddInfrastructure(configuration)` را فراخوانی کند.
4. برای فعال‌کردن Agent، `Agent:Enabled=true` قرار دهید و `OpenAiCompatible` را تنظیم کنید. Agent به‌صورت پیش‌فرض خاموش است.
5. کاربر باید احراز هویت شده و claim از نوع `ClaimTypes.NameIdentifier` داشته باشد.

## محدودیت‌ها

- فایل `Program.cs` و Solution در snapshot ارسالی نبودند؛ بنابراین فراخوانی واقعی `AddInfrastructure` و build کل solution قابل تأیید نبود.
- در محیط تولید این بسته .NET SDK موجود نبود؛ build، restore و تست خودکار اجرا نشده‌اند.
- افزودن به سبد، موجودی را رزرو یا کم نمی‌کند و پرداخت انجام نمی‌دهد. موجودی و قیمت باید در زمان ایجاد سفارش دوباره اعتبارسنجی شوند.
- اجرای ابزارها ترتیبی است. محدودیت دور، تعداد Tool Call، زمان اجرا و اندازه خروجی اعمال می‌شود.
- جلوگیری از تکرار `tool_call_id` فقط در محدوده همان اجرای Agent است و جایگزین idempotency پایدار دیتابیس نیست.
