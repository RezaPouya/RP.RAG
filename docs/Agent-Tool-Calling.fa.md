# پیاده‌سازی Agent و Tool Calling در RP.RAG

## دامنه

این پیاده‌سازی Agent را به API بیرونی با قرارداد OpenAI-compatible و مسیر Chat Completions متصل می‌کند. فعلاً فقط ابزارهای سبد خرید و Bookmark در اختیار مدل هستند. پرداخت، ثبت سفارش، رزرو موجودی و دسترسی مستقیم به دیتابیس در محدوده نیستند.

## معماری

- `Application/Agents`: قراردادهای مستقل از Provider برای پیام، درخواست، پاسخ، تعریف ابزار و نتیجه اجرا.
- `IAgentModel`: قرارداد ارتباط با مدل؛ بدون وابستگی به HTTP یا OpenAI SDK.
- `OpenAiCompatibleAgentModel`: Adapter مربوط به `POST chat/completions`؛ تبدیل پیام‌ها، `tools`, `tool_choice`, `tool_calls` و پاسخ‌های `tool`.
- `AgentOrchestrator`: حلقه محدود اجرای مدل و ابزار؛ حداکثر تعداد دورهای اجرای ابزار، تعداد ابزار، زمان اجرا و اندازه نتیجه کنترل می‌شود؛ پس از آخرین دور ابزار، یک درخواست مدل دیگر برای تولید پاسخ نهایی رزرو می‌شود.
- `IAgentToolExecutor`: مرز اجرای ابزارهای مجاز.
- `ShoppingAgentToolExecutor`: allow-list هفت ابزار سبد و Bookmark؛ اعتبارسنجی آرگومان و فراخوانی `IShoppingService`.
- `AskService`: Retrieval و حافظه فعلی را حفظ می‌کند و در صورت فعال بودن Agent، Context را به Orchestrator می‌دهد.

## ابزارهای در دسترس

| نام | آرگومان‌ها |
|---|---|
| `get_cart` | `{}` |
| `add_to_cart` | `productId`, `quantity` |
| `set_cart_quantity` | `productId`, `quantity` |
| `remove_from_cart` | `productId` |
| `get_bookmarks` | `{}` |
| `bookmark_product` | `productId` |
| `remove_bookmark` | `productId` |

هیچ ابزار پرداخت یا ثبت سفارش ثبت نشده است. `userId` در هیچ Tool Schema وجود ندارد؛ شناسه کاربر از `ClaimsPrincipal` احراز هویت‌شده در سرور استخراج می‌شود.

## پیکربندی

در `src/RP.Rag.Web/appsettings.json` بخش‌های زیر اضافه شده‌اند. Agent در فایل تنظیمات Web فعال است و Provider پیش‌فرض GapGPT DeepSeek است. کلید را در `src/RP.Rag.Web/appsettings.Development.json` بگذارید؛ این فایل در `.gitignore` ثبت شده و commit نمی‌شود. در محیط‌های بدون این فایل، متغیرهای `DeepSeek__ApiKey` و `OpenAiCompatible__ApiKey` جایگزین آن هستند. در صورت استفاده از سرویس دیگر، `BaseUrl` و `Model` را تغییر دهید.

```json
{
  "Agent": {
    "Enabled": true,
    "MaxRounds": 5,
    "MaxToolCalls": 8,
    "MaxExecutionSeconds": 120,
    "MaxToolResultCharacters": 12000
  },
  "OpenAiCompatible": {
    "BaseUrl": "https://api.gapgpt.ir/v1/",
    "ApiKey": "",
    "Model": "deepseek-v4.1-flash",
    "RequireApiKey": true,
    "TimeoutSeconds": 120,
    "Temperature": 0.2,
    "MaxTokens": 2048
  }
}
```

> **Important:** Do not put the API key in the tracked `appsettings.json`. Use the gitignored `appsettings.Development.json`, or set `DeepSeek__ApiKey` and `OpenAiCompatible__ApiKey` in the environment.

برای اجرای واقعی، کلید را در `src/RP.Rag.Web/appsettings.Development.json` قرار دهید (این فایل در `.gitignore` است) یا آن را با `DeepSeek__ApiKey` و `OpenAiCompatible__ApiKey` در Environment Variables تنظیم کنید. کلید را در هیچ فایل tracked نگذارید.

`BaseUrl` باید ریشه نسخه API باشد؛ Adapter مسیر `chat/completions` را به آن اضافه می‌کند. مقدار پیش‌فرض پروژه `https://api.gapgpt.ir/v1/` و مدل پیش‌فرض `deepseek-v4.1-flash` است. کلید در `appsettings.Development.json` (gitignored) یا در متغیر محیطی `OpenAiCompatible__ApiKey` قرار می‌گیرد و هرگز در فایل‌های tracked نوشته نمی‌شود.

## Guardrailها

Guardrail ورودی Laya نیز به‌روزرسانی شده تا مشاهده و مدیریت سبد خرید و Bookmark را در محدوده مجاز بداند؛ پرداخت، Checkout و ثبت سفارش همچنان خارج از محدوده هستند.

## الزامات سرویس بیرونی

صرفاً داشتن مسیر `chat/completions` کافی نیست. سرویس و مدل انتخاب‌شده باید موارد زیر را پشتیبانی کنند:

1. `tools` با نوع `function` و `tool_choice: auto`.
2. پاسخ `message.tool_calls` با `id`, `function.name` و `function.arguments`.
3. دریافت پیام `assistant` حاوی `tool_calls` به‌همراه پیام‌های `tool` دارای `tool_call_id` در درخواست بعدی.
4. قالب `max_tokens` که در این Adapter ارسال می‌شود.

سازگاری API بین ارائه‌دهندگان کامل و یکسان نیست؛ قبل از استفاده عملی، یک تست واقعی با مدل و حساب ارائه‌دهنده انجام دهید.

## امنیت و رفتار

- فقط ابزارهای ثبت‌شده در `ShoppingAgentToolExecutor` قابل اجرا هستند.
- آرگومان‌ها از خروجی مدل می‌آیند و سمت سرور اعتبارسنجی می‌شوند.
- کاربر باید احراز هویت شده باشد و `ClaimTypes.NameIdentifier` معتبر داشته باشد.
- شناسه کاربر هرگز از مدل یا JSON آرگومان ابزار دریافت نمی‌شود.
- محصول و موجودی در `ShoppingService` دوباره بررسی می‌شوند.
- نتیجه خطای ابزار به مدل برگردانده می‌شود تا پاسخ نهایی موفقیت جعلی اعلام نکند.
- پاسخ ابزار، شناسه فراخوانی و دورهای اجرا در حافظه همان درخواست نگهداری می‌شوند؛ فقط پاسخ نهایی در Conversation ذخیره می‌شود. نام ابزار، موفقیت/شکست و زمان اجرا به‌صورت structured log ثبت می‌شود؛ آرگومان‌ها و محتوای سبد در لاگ ثبت نمی‌شوند.
- چون مدل بیرونی است، متن سؤال، Context بازیابی‌شده و نتیجه ابزارهایی مثل سبد خرید/Bookmark برای تولید پاسخ به Provider ارسال می‌شوند. پیش از فعال‌سازی باید سیاست حریم خصوصی و شرایط نگهداری داده همان Provider بررسی شود؛ شناسه داخلی کاربر به Provider ارسال نمی‌شود.
- تکرار `tool_call_id` در یک اجرای Agent رد می‌شود. این مکانیزم idempotency توزیع‌شده یا جایگزین ثبت idempotency در دیتابیس نیست.
- اجرای ابزارها ترتیبی است؛ پرداخت، سفارش و رزرو موجودی ارائه نمی‌شوند.

## تغییر در مسیر Ask

وقتی `Agent:Enabled=false` باشد، مسیر تولید پاسخ قبلی (`IAnswerGenerator`) حفظ می‌شود. وقتی فعال باشد:

1. Guardrail فعلی اجرا می‌شود.
2. پیام کاربر و Conversation با شناسه کاربر احراز هویت‌شده مدیریت می‌شوند.
3. Hybrid Retrieval و Product Catalog مانند قبل اجرا می‌شوند.
4. حتی اگر محصولی پیدا نشود، مدل فراخوانی می‌شود تا درخواست‌هایی مثل مشاهده سبد خرید همچنان امکان اجرای ابزار داشته باشند؛ در عین حال به مدل گفته می‌شود محصولی جعل نکند.
5. Agent پاسخ نهایی را تولید می‌کند و فقط پاسخ نهایی همراه Product IDs بازیابی‌شده ذخیره می‌شود.

## راه‌اندازی و بررسی

1. `Agent:Enabled` را فعال و `OpenAiCompatible` را با مقادیر سرویس واقعی تنظیم کنید.
2. مطمئن شوید Web در Composition Root خود `AddInfrastructure(builder.Configuration)` را فراخوانی می‌کند.
3. ابتدا با درخواست ساده بدون ابزار، پاسخ متنی را بررسی کنید.
4. سپس `get_cart` و `get_bookmarks` را تست کنید.
5. `add_to_cart` را با محصول فعال و موجود و سپس محصول نامعتبر/ناموجود تست کنید.
6. درخواست کاربر بدون احراز هویت و شناسه Conversation متعلق به کاربر دیگر را تست کنید.
7. لاگ‌ها را از نظر خطای Provider، تعداد Tool Call و خطاهای اعتبارسنجی بررسی کنید.

## محدودیت اعتبارسنجی این بسته

Snapshot ارسالی فایل `Program.cs` و فایل Solution (`.sln`/`.slnx`) نداشت؛ بنابراین Composition Root و ساختار build کل solution قابل بررسی نبود. همچنین محیط تولید این بسته .NET SDK نداشت؛ `dotnet restore`, `dotnet build` و تست خودکار اجرا نشده‌اند. فایل‌ها و ارجاعات به‌صورت ایستا بازبینی شده‌اند، اما این بسته را نباید build-verified دانست. برای تأیید قطعی build، باید فایل‌های واقعی Solution و `Program.cs` نیز در دسترس باشند و تست با Provider واقعی اجرا شود.
