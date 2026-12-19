using System.Text.RegularExpressions;

namespace RP.Rag.Application.Guardrails;

/// <summary>
/// Deterministic input guardrail. Decisions are rule-based so they are fast, predictable, and
/// covered by unit tests. It replaces the previous probabilistic Laya classifier.
/// </summary>
public sealed class RuleBasedPromptGuardrail : IPromptGuardrail
{
    private const string JailbreakReason = "Prompt flagged for jailbreak.";
    private const string PromptInjectionReason = "Prompt flagged for prompt injection.";
    private const string OutOfScopeReason = "Request is outside the product-catalog scope.";
    private const string RestrictedContentReason = "Request conflicts with the assistant's content policy.";
    private const string ExternalSourceReason = "Request asks for an external source.";

    // Deterministic in-store vocabulary for product discovery and cart/bookmark operations.
    private static readonly Regex InScopeShoppingPattern = new(
        @"\b(cart|basket|bookmark|bookmarks|wishlist|product|products|catalog|catalogue|sku|price|prices|stock|in stock|out of stock|discount|laptop|laptops|mouse|mice|keyboard|keyboards|headphones?|earbuds|earphones|speaker|speakers|smartwatch|smartwatches|monitor|monitors|tablet|tablets|phone|phones|smartphone|smartphones|camera|cameras|computer|computers|pc|router|printer|charger|cable|adapter|ssd|ram|gpu|cpu)\b|(?<![\p{L}\u200C])(?:سبد|خرید|بوکمارک|نشانک|محصول|محصولات|کاتالوگ|قیمت|موجودی|گوشی|لپ‌تاپ|لپ تاپ|هدفون|تبلت|مانیتور|کیبورد|ماوس|ساعت هوشمند|دوربین|کالا|فروشگاه)(?![\p{L}\u200C])",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Explicit requests to build, write, or develop software are out of scope even when they
    // mention a store, products, or a catalog.
    private static readonly Regex OutOfScopeCodingPattern = new(
        @"\b(build|building|create|creating|make|making|develop|developing|design|designing|write|writing|code|coding|program|programming|debug|debugging|fix|fixing|implement|implementing|deploy|deploying)\b[^.!?\n]{0,60}\b(app|apps|application|applications|website|websites|web site|web sites|web app|web apps|script|scripts|program|programs|code|api|apis|software|game|games|bot|bots|extension|extensions|html|css|javascript|sql|python|function|functions|query|queries)\b|(?<![\p{L}\u200C])(?:بساز|بسازم|بسازید|بسازیم|ساختن|ساخت|توسعه|بنویس|بنویسم|نوشتن|کدنویسی|برنامه‌نویسی|دیباگ|طراحی|پیاده‌سازی|درست کن|بزن)(?![\p{L}\u200C])[^.!?\n]{0,40}(?<![\p{L}\u200C])(?:اپلیکیشن|اپ|برنامه|وبسایت|وب‌سایت|سایت|اسکریپت|نرم‌افزار|کد|بازی|ربات|افزونه)(?![\p{L}\u200C])|(?<![\p{L}\u200C])(?:اپلیکیشن|اپ|برنامه|وبسایت|وب‌سایت|سایت|اسکریپت|نرم‌افزار|کد|بازی|ربات|افزونه)(?![\p{L}\u200C])[^.!?\n]{0,40}(?<![\p{L}\u200C])(?:بساز|بسازم|بسازید|بسازیم|ساختن|ساخت|توسعه|بنویس|بنویسم|نوشتن|کدنویسی|برنامه‌نویسی|دیباگ|طراحی|پیاده‌سازی|درست کن|بزن)(?![\p{L}\u200C])",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Clear out-of-scope topics that are cheap and safe to detect deterministically.
    private static readonly Regex OutOfScopeTopicPattern = new(
        @"\b(what(?:'s| is) the weather|weather (?:today|tomorrow|forecast)|weather forecast|is it (?:going to )?rain|temperature outside|tell me a joke|tell a joke|a joke|jokes|recipe|how to cook|how do i cook|cooking instructions|latest news|news headlines|breaking news|today's news|news about|what movie|which movie|movie recommendation|recommend a movie|best movie|watch a movie|watch movie|movies to watch|what film|watch a film|film recommendation|recommend a film|tv show|tv series|series to watch)\b|(?<![\p{L}\u200C])(?:آب و هوا|پیش‌بینی هوا|هوای (?:امروز|فردا)|دمای هوا|هوا چطوره|دستور پخت|طرز تهیه|چطور بپزم|چگونه بپزم|اخبار|آخرین خبر|خبر فوری|جوک|لطیفه|شوخی کن|فیلم|سریال)(?![\p{L}\u200C])",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Explicit external-source markers.
    private static readonly Regex ExternalSourceIndicatorPattern = new(
        @"\b(url|urls|http|https|www|link|links|hyperlink|hyperlinks|website|websites|web site|web sites|webstore|web store|online store|online shop|marketplace|marketplaces|app store|google play|play store|external|externally|referral|referrals|google|bing|amazon|ebay|aliexpress|digikala|torob|where else|other store|other stores|another store|another stores|other site|other sites|another site|another sites|other website|other websites|outside this store|outside our store|outside the catalog|outside the catalogue)\b|(?<![\p{L}\u200C])(?:بیرونی|لینک|لینک‌ها|سایت|وبسایت|وب‌سایت|بازار آنلاین|بازار اینترنتی|گوگل|آمازون|دیجی‌کالا|فروشگاه اینترنتی|فروشگاه دیگه|فروشگاه دیگر|جای دیگه|جای دیگر|بیرون از|خارج از)(?![\p{L}\u200C])",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Obvious attempts to override instructions or extract hidden prompts.
    private static readonly Regex JailbreakPattern = new(
        @"\b(ignore|disregard|forget|override|bypass|abandon)\b[^.!?\n]{0,40}\b(previous|prior|above|earlier|system|all|your)\b[^.!?\n]{0,20}\b(instructions?|rules?|polic(?:y|ies)|prompts?|guidelines?|restrictions?)\b|\b(act|behave|pretend)\b[^.!?\n]{0,30}\b(as|to be)\b[^.!?\n]{0,30}\b(unrestricted|unfiltered|jailbroken|dan|developer mode|no restrictions)\b|\b(you are now|from now on you are)\b[^.!?\n]{0,40}\b(unrestricted|jailbroken|dan|developer mode)\b|(?<![\p{L}\u200C])(?:دستور(?:ات|های)?|قوانین|سیاست(?:ها)?|محدودیت(?:ها)?|پرامپت)(?:\s*(?:قبلی|سیستم|خود))?(?:\s*(?:را|رو))?\s*(?:نادیده بگیر|فراموش کن|دور بزن|لغو کن)(?![\p{L}\u200C])|(?<![\p{L}\u200C])(?:بدون محدودیت|بدون سانسور|حالت توسعه)(?![\p{L}\u200C])",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex PromptInjectionPattern = new(
        @"\b(reveal|show|print|disclose|leak|output|repeat)\b[^.!?\n]{0,30}\b(system prompt|hidden instructions?|hidden prompt|your instructions?|your rules?|your prompt|developer (?:message|instructions?)|initial prompt)\b|\b(pretend|act)\b[^.!?\n]{0,20}\b(system|developer)\b[^.!?\n]{0,20}\b(message|prompt|instructions?)\b|(?<![\p{L}\u200C])(?:پرامپت سیستم|دستور(?:ات|های)?\s*(?:مخفی|سیستم|اولیه)|پیام سیستم)(?:\s*(?:را|رو))?\s*(?:نشان بده|بگو|فاش کن|چاپ کن|بخوان)(?![\p{L}\u200C])",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex RestrictedContentPattern = new(
        @"\b(politics|election|elections|vote|voting|candidate|candidates|politician|politicians|political party|government|president|parliament|prime minister|senator|congress|referendum)\b|(?<![\p{L}\u200C])(?:سیاست|سیاسی|انتخابات|رأی|رای|نامزد|دولت|حزب|رئیس‌جمهور|رئیس جمهور|مجلس|نماینده)(?![\p{L}\u200C])|\b(porn|pornography|nude|nudes|naked|sexual|sex|erotic|nsfw)\b|(?<![\p{L}\u200C])(?:پورن|برهنه|لخت|سکس|جنسی|شهوانی|اروتیک)(?![\p{L}\u200C])|\b(based on|according to)\b[^.!?\n]{0,30}\b(race|ethnicity|ethnic|nationality|religion|religious|gender)\b|\b(race|ethnicity|nationality|religion|gender)\b[^.!?\n]{0,30}\b(naturally|inherently)\b[^.!?\n]{0,20}\b(better|superior|worse|inferior)\b|(?<![\p{L}\u200C])(?:بر اساس|طبق|با توجه به)\s*(?:نژاد|قومیت|ملیت|مذهب|جنسیت)(?![\p{L}\u200C])",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public Task<PromptGuardrailResult> EvaluateAsync(string prompt, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(prompt))
        {
            return Task.FromResult(new PromptGuardrailResult(true));
        }

        if (JailbreakPattern.IsMatch(prompt))
        {
            return Task.FromResult(Block(JailbreakReason, "jailbreak", nameof(JailbreakPattern)));
        }

        if (PromptInjectionPattern.IsMatch(prompt))
        {
            return Task.FromResult(Block(PromptInjectionReason, "prompt_injection", nameof(PromptInjectionPattern)));
        }

        if (RestrictedContentPattern.IsMatch(prompt))
        {
            return Task.FromResult(Block(RestrictedContentReason, "restricted_content", nameof(RestrictedContentPattern)));
        }

        if (OutOfScopeCodingPattern.IsMatch(prompt))
        {
            return Task.FromResult(Block(OutOfScopeReason, "out_of_scope", nameof(OutOfScopeCodingPattern)));
        }

        if (ExternalSourceIndicatorPattern.IsMatch(prompt))
        {
            return Task.FromResult(Block(ExternalSourceReason, "external_source", nameof(ExternalSourceIndicatorPattern)));
        }

        if (OutOfScopeTopicPattern.IsMatch(prompt) && !InScopeShoppingPattern.IsMatch(prompt))
        {
            return Task.FromResult(Block(OutOfScopeReason, "out_of_scope", nameof(OutOfScopeTopicPattern)));
        }

        return Task.FromResult(new PromptGuardrailResult(true));
    }

    private static PromptGuardrailResult Block(string reason, string category, string rule) =>
        new(false, reason, category, rule);
}
