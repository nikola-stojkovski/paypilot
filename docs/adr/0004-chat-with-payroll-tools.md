# 0004. The chat answers from payroll tools

Date: 2026-11-26
Status: Accepted

## Context

Until now the chat had no payroll data, so every pay question got "I don't know." (ADR 0003). The chat has to answer questions like "Why is my November net pay lower?" from the employee's real payslips, without the model doing payroll maths, seeing other employees' data, or sending personal data to a model provider.

## Decision

- **Payroll lives in Domain and Application, not in the AI layer.** Domain holds the countries, the net-pay rules (the only place net pay is calculated, rounding half away from zero) and payslips that always take their deductions from those rules. Application holds `IPayrollService` with four use cases for the signed-in employee: profile, one payslip, a comparison of two months, and a net-pay calculation. It does the validation and the tenant check.
- **Application services are used through interfaces.** Callers (API controllers, AI tools, later the MCP server) depend on `IPayrollService`, so they can be tested with a stub and the service can be decorated, for example to audit every access to pay data. This replaces the `IPayslipService` example in ADR 0001. Application defines `IPayrollRepository` and `ICurrentUser` for what it needs from outside.
- **The tools are thin adapters.** `PayrollTools` in `PayPilot.Infrastructure.Ai` has one method per tool: a description for the model and one call to `IPayrollService`. Tools are designed around questions, not tables: `ComparePayslips` returns both payslips and the differences calculated in code.
- **Identity never comes from the model or the chat.** No tool takes an employee or tenant parameter; a test fails if one appears. The signed-in user comes from `ICurrentUser`. Until authentication exists, a development user from configuration is registered in Development only; in any other environment there is no `ICurrentUser`, so requests that need one fail.
- **One chat pipeline, in this order** (first is outermost), defined once in `UsePayPilotPipeline`:
  1. `ConfigureOptions`: temperature 0 unless the caller sets it (ADR 0003).
  2. Function invocation: at most 4 rounds; every tool call logged with its arguments, duration and result size, never the result content.
  3. PII redaction: masks IBANs, EMBGs and emails in every message, user text and tool results, on both the normal and the streaming path.
  4. OpenTelemetry: inside redaction, so traces record only what the model receives.
- **Tool results carry the currency and country names**, and amounts are written with the currency code. The system prompt tells the model to use tools for every question about the employee, never to calculate, and never to ask anyone to prove who they are. Today's date is added by code.
- **Synthetic data stays in memory** behind `IPayrollRepository`: two tenants, five employees, twelve payslips each for 2026, with fixed values so demo questions and evals have known answers.

## Why

Measured in the Phase 2 labs on qwen3:4b-instruct, CPU only:

- **Provider types stay out of business code.** The same business code ran unchanged on Ollama's own API, the OpenAI protocol and a fake client, with identical answers from the two real ones. A reference test kept provider SDKs out of the business project. Evidence: [provider switch findings](https://github.com/nikola-stojkovski/ai-labs/blob/main/phase-02/provider-switch/FINDINGS.md).
- **Redaction has to sit inside function invocation.** Outside it, the redactor ran once, before any tool result existed, and the tool's IBAN, email and EMBG reached the model. Inside it, nothing leaked, on both paths. Evidence: [PII redaction findings](https://github.com/nikola-stojkovski/ai-labs/blob/main/phase-02/pii-redaction/FINDINGS.md).
- **Design fixed what prompt rules didn't.** With three tools and prompt rules, 4 of 6 questions were right: a profile question was refused, "$" appeared for a salary paid in dinars, "RS" was read as Russia, and a comparison regressed to "Let me retrieve…" with no tool call. Currency and country names in the results and a `ComparePayslips` tool made it 7 of 7, including a false premise the model corrected with the difference calculated in code. Evidence: [payroll tools findings](https://github.com/nikola-stojkovski/ai-labs/blob/main/phase-02/tools/FINDINGS.md).
- **In PayPilot itself**, all eight test questions are answered correctly in the Angular chat as the development user: a lookup, the November vs October comparison, a what-if, the country, another employee's payslip (refused), a month with no payslip, a false premise, and the November question with an email and an EMBG typed in. The last one needed two prompt fixes, found by testing variants of the same question:
  - With an introduction ("I'm Ana. Why is my November net pay lower?", nothing masked) the model gave the exact off-topic reply. An extra rule saying introductions are normal changed nothing; removing the exact off-topic sentence from the prompt fixed it.
  - With the email and EMBG masked, the model then said it had no November data and didn't call a tool. Explaining in the prompt that a marker only means a detail was removed fixed it.

## Consequences

- Every question that needs a tool is at least two model calls, and the tool definitions are sent with every call (about 500 input tokens for four tools). New tools are added per user question, not per table.
- The off-topic rule no longer dictates an exact sentence (a change to ADR 0003). An exact canned reply acted as an attractor: the model escaped into it whenever a message looked unusual, such as one starting with an introduction. Off-topic answers now vary in wording, so tests check their meaning, not their text. The "I'm Ana" case goes into the Phase 5 eval set.
- Redaction changes what the model reads, so the prompt explains the markers ([EMAIL], [EMBG], [IBAN]). Without that, masked details read as missing data.
- Redaction only catches fixed-format identifiers. Names and salaries pass through, so the main protection is that tools return only what an answer needs; redaction is the safety net. Its log counts are per model call, not per question.
- Text the model writes before a tool call ("Let me check…") can stream to the browser. A status event in the SSE stream is a later change.
- The chat has no history yet: every message is answered on its own.
- No second provider yet. The cloud model is a separate decision (Phase 9).
- Leave requests from chat are deferred. The extraction lab showed the design to use (the model copies dates as said, code resolves the calendar, the employee confirms before anything is submitted). Evidence: [leave extraction findings](https://github.com/nikola-stojkovski/ai-labs/blob/main/phase-02/extraction/FINDINGS.md).
- No `Money` type yet: results carry one currency field per payslip or calculation.
- EF Core replaces the in-memory repository when the data has to persist; Application and the tools don't change.
- Updates ADR 0003: pay questions are now answered from tool results instead of "I don't know.", and off-topic questions no longer get an exact reply. The rule that data-dependent instructions travel with the data still holds.
