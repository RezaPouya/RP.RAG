# RP.RAG Software Factory — Process Diagram

```mermaid
flowchart TD
    A["ثبت Task"] --> B["Triage و شفاف‌سازی اولیه"]
    B --> C{"ابهام مهم وجود دارد؟"}
    C -->|بله| D["grilling"]
    D --> E{"نیاز به ثبت Glossary و تصمیمات؟"}
    E -->|بله| F["grill-with-docs"]
    E -->|خیر| G["تثبیت تصمیمات"]
    F --> G
    C -->|خیر| G
    G --> H["to-spec"]
    H --> I["SPEC.md محلی"]
    I --> J["بررسی Scope، Risk و Acceptance Criteria"]
    J --> K{"Human Owner اجازه شروع داده؟"}
    K -->|خیر| L["بازنگری Spec / توقف"]
    L --> H
    K -->|بله| M["ساخت Context اختصاصی"]
    M --> N["بررسی Git Status و شاخه فعلی"]
    N --> O["تأیید محدوده و شاخه Task"]
    O --> P["پیاده‌سازی Task"]
    P --> Q["Quality Gates و تست"]
    Q --> R["Agent Review"]
    R --> S{"تأیید فنی؟"}
    S -->|خیر| T["ثبت Rejection و Evidence"]
    T --> U["Attempt تازه پس از هماهنگی مالک"]
    U --> P
    S -->|بله| V["Human Review"]
    V --> W{"Human Approval؟"}
    W -->|خیر| T
    W -->|بله| X["ثبت HUMAN_APPROVED / DONE"]
```

## Stage summary

1. **Understand:** clarify the problem and settle decisions.
2. **Specify:** write a local, reviewable specification.
3. **Prepare:** approve scope, create a task context, verify the current branch.
4. **Execute:** implement within the approved Task scope.
5. **Verify:** tests, quality gates, evidence, and review.
6. **Accept:** Human Owner gives final approval.

Keep the workflow proportional to the Task; use a separate branch only when the owner or repository workflow calls for one.


