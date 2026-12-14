import { useRef, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useAuth } from "@/auth/use-auth";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { ApiRequestError } from "@/lib/api-client";
import QRCode from "qrcode";
import { getReport, getHistory, getUnits, getRecords, saveRecord, type Change } from "@/api/assets";

const panel = "grid min-w-0 gap-3 rounded-xl border border-[var(--color-border)] bg-[var(--color-card)] p-4";
const subtle = "text-sm text-[var(--color-muted-foreground)]";

function Label({ id }: { id: string }) {
  const { t } = useTranslation("common");
  const image = useQuery({ queryKey: ["asset-label", id], queryFn: () => QRCode.toDataURL(id, { width: 320 }), gcTime: 0 });
  return image.data ? <a className="underline" href={image.data} download={id + ".png"}>{t("product.label")}</a> : null;
}

export function AssetsPage() {
  const { user, impersonation } = useAuth();
  return <Register key={[user?.tenant, user?.id, impersonation?.actorUserId].join(":")} />;
}

function Register() {
  const { t, i18n } = useTranslation("common");
  const { user, permissionsHydrated, impersonation } = useAuth();
  const [page, setPage] = useState(1);
  const client = useQueryClient();
  const canView = !!user?.permissions.includes("Permissions.Assets.Records.View");
  const canEdit = !impersonation && !!user?.permissions.includes("Permissions.Assets.Records.Manage");
  const scope = ["assets", user?.tenant, user?.id] as const;
  const [selected, select] = useState("");
  const [filter, setFilter] = useState("");
  const lookup = useRef<HTMLInputElement>(null);
  const [search, setSearch] = useState<Record<string, string>>({});
  const units = useQuery({ queryKey: [...scope, "units"], queryFn: getUnits,
    enabled: canView && permissionsHydrated, retry: false, gcTime: 0 });
  const unitId = (selected ? units.data?.find(u => u.id === selected) : units.data?.[0])?.id ?? "";
  const list = useQuery({
    queryKey: [...scope, unitId, page, filter, search], queryFn: () => getRecords(unitId, page, filter, search),
    enabled: canView && permissionsHydrated && !!unitId, retry: false, gcTime: 0,
  });
  const mutation = useMutation({
    mutationFn: (change: Change) => saveRecord(unitId, change, search.round),
    onSuccess: () => client.invalidateQueries({ queryKey: scope }),
    retry: false, gcTime: 0,
  });

  function submit(event: FormEvent<HTMLFormElement>, action: Change["action"], code?: string, version = 0) {
    event.preventDefault();
    const form = event.currentTarget;
    const fields = Object.fromEntries(Array.from(new FormData(form), ([key, value]) => [key, String(value)] as const));
    mutation.mutate({
      ...(action === "charge" ? {
        charge: { itemCode: fields.itemCode, sourceLine: fields.sourceLine, quantity: Number(fields.quantity),
          unit: fields.unit as "hour" | "piece", currency: fields.currency, unitPrice: Number(fields.unitPrice) },
      } : { ...fields, intervalDays: fields.intervalDays ? Number(fields.intervalDays) : undefined }),
      code: code ?? String(fields.code), version, action,
    }, { onSuccess: () => {
      form.reset();
      if (action === "scan") {
        if (search.stocktake === "unscanned") setPage(1);
        lookup.current?.select();
      }
    } });
  }

  if (!permissionsHydrated) return <p role="status">{t("product.loading")}</p>;
  if (!canView) return <p role="alert">{t("product.denied")}</p>;
  const error = units.error ?? list.error ?? mutation.error;
  const status = error instanceof ApiRequestError ? error.status : 0;

  const busy = mutation.isPending;

  return (
    <section className="mx-auto grid max-w-5xl gap-5 text-[var(--color-foreground)]">
      <header className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="font-display text-2xl font-bold">{t("product.title")}</h1>
          <p className={subtle}>{t("product.summary")}</p>
        </div>
        <Button variant="outline" onClick={() => { mutation.reset(); void client.invalidateQueries({ queryKey: scope }); }}>{t("product.retry")}</Button>
      </header>
      {error && <p role="alert" className="text-[var(--color-destructive)]">
        {status === 403 || status === 401 ? t("product.denied") : status === 409 ? t("product.conflict")
          : status === 400 || status === 422 ? t("product.invalid") : t("product.failure")}
      </p>}
      {mutation.isSuccess && <p role="status">{t("product.saved")}</p>}
      {units.isPending && <p role="status">{t("product.loading")}</p>}
      {units.data?.length === 0 && <p role="status">{t("product.noUnit")}</p>}
      {!!units.data?.length && <div className={panel + " sm:grid-cols-2"}>
        <label>{t("product.unit")}
          <select className="block w-full rounded-md border bg-[var(--color-card)] p-2" value={unitId} disabled={busy}
            onChange={e => { select(e.target.value); setPage(1); setSearch({}); mutation.reset(); }}>
            {units.data.map(u => <option key={u.id} value={u.id}>{i18n.dir() === "rtl" && u.arabicName || u.name}</option>)}
          </select>
        </label>
        <label>{t("product.filter")}
          <select className="block w-full rounded-md border bg-[var(--color-card)] p-2" value={filter}
            onChange={e => { setFilter(e.target.value); setPage(1); }}>
            <option value="">{t("product.all")}</option>
            <option value="due">{t("product.reminders")}</option>
            <option value="missing">{t("product.exceptions")}</option>
          </select>
        </label>
        <form key={unitId} className="grid min-w-0 gap-3 sm:col-span-2 sm:grid-cols-2 lg:grid-cols-3" onSubmit={e => {
          e.preventDefault();
          const next = Object.fromEntries(Array.from(new FormData(e.currentTarget), ([k,v]) => [k, String(v).trim()]));
          if (next.round && next.round === search.round) next.stocktake = search.stocktake ?? "";
          setPage(1);
          setSearch(next);
        }}>
          <label className="min-w-0">{t("product.search")}<Input ref={lookup} dir="ltr" name="search" maxLength={64} /></label>
          <label>{t("product.category")}<Input name="category" dir="auto" maxLength={160} /></label>
          <label>{t("product.location")}<Input name="location" dir="auto" maxLength={160} /></label>
          <label>{t("product.round")}<Input name="round" dir="ltr" maxLength={36} /></label>
          <div className="flex flex-wrap items-end gap-2 sm:col-span-2"><Button type="button" variant="outline" onClick={e => {
            const form = e.currentTarget.form!;
            (form.elements.namedItem("round") as HTMLInputElement).value = crypto.randomUUID();
            form.requestSubmit();
            lookup.current?.select();
          }}>{t("product.start")}</Button>
          <Button className="bg-[var(--brand-800)]" type="submit">{t("product.find")}</Button></div>
        </form>
        {search.round && <div className="grid min-w-0 gap-2 border-t pt-3 sm:col-span-2 sm:grid-cols-2">
          <label className="min-w-0">{t("product.stocktake")}
            <select className="block w-full rounded-md border bg-[var(--color-card)] p-2"
              aria-describedby="stocktake-note" disabled={busy} value={search.stocktake ?? ""}
              onChange={event => { setPage(1); setSearch({ ...search, stocktake: event.target.value }); }}>
              <option value="">{t("product.all")}</option>
              <option value="unscanned">{t("product.absent")}</option>
              <option value="mismatch">{t("product.wrong")}</option>
              <option value="matched">{t("product.match")}</option>
            </select>
          </label>
          <p className={subtle + " wrap-anywhere"} id="stocktake-note">
            {t("product.activeRound")} <bdi dir="ltr">{search.round}</bdi><br />{t("product.stocktakeHint")}
          </p>
        </div>}
      </div>}
      {unitId && !units.error && <>
      {canEdit && !list.isError && <form key={unitId} className={panel} onSubmit={e => submit(e, "register")}>
        <p className={subtle}>{t("product.format")}</p>
        <div className="grid gap-3 sm:grid-cols-2">
          <label>{t("product.code")}<Input name="code" required maxLength={64} dir="ltr" /></label>
          <label>{t("product.name")}<Input dir="auto" name="text" required maxLength={160} /></label>
          <label>{t("product.category")}<Input dir="auto" name="category" required maxLength={160} /></label>
          <label>{t("product.location")}<Input dir="auto" name="location" required maxLength={160} /></label>
        </div>
        <Button className="justify-self-start bg-[var(--brand-800)]" disabled={busy} type="submit">{t("product.register")}</Button>
      </form>}
      {list.isPending && <p role="status">{t("product.loading")}</p>}
      {!list.isError && list.data?.items.length === 0 && <p role="status">{t("product.empty")}</p>}
      {!list.isError && list.data?.items.map(({ id, observed, code, version, data }) => (
        <article className={panel + " wrap-anywhere"} key={unitId + code + ":" + version}>
          <h2 className="font-mono text-lg font-semibold"><bdi dir="ltr">{code}</bdi></h2>
          <Label id={id} />
          <p><bdi>{data.category}</bdi> · <bdi>{data.name}</bdi> · <bdi>{data.location}</bdi></p>
          <strong>{t(`product.${data.status}` as const)}</strong>
          {data.holder && <p>{t("product.holder")} · <bdi>{data.holder}</bdi></p>}
          {data.exception && <p role="status">{t("product.exceptions")} · <bdi>{data.exception}</bdi></p>}
          {data.nextService && <p>{t("product.nextService")} · <bdi>{data.nextService}</bdi>
            {" · "}{t("product.interval")} {data.intervalDays}
            {data.nextService <= list.data!.today && <strong> · {t(data.nextService === list.data!.today ? "product.today" : "product.late")}</strong>}
          </p>}
          {data.due && <p className={subtle}>{t("product.due")} · <bdi>{data.due}</bdi>
            {data.due === list.data?.today && <strong> · {t("product.today")}</strong>}
            {data.due < (list.data?.today ?? "") &&  <strong className="text-[var(--color-destructive)]"> · {t("product.late")}</strong>}
          </p>}
          {data.serviceType && <p>{t(`product.${data.serviceType}` as const)}</p>}
          {data.technician && <p>{t("product.technician")} · <bdi>{data.technician}</bdi></p>}
          <ServiceReport id={id} unitId={unitId} version={version} />
          <History id={id} unitId={unitId} version={version} />
          {search.round && <div className={panel}>
            <strong role="status">{t(!observed ? "product.absent" : observed === data.location ? "product.match" : "product.wrong")}</strong>
            {observed && <bdi>{observed}</bdi>}
            {!observed && canEdit && <form onSubmit={e => submit(e, "scan", code, version)}>
              <label>{t("product.observed")}<Input name="location" dir="auto" maxLength={160} required /></label>
              <Button className="bg-[var(--brand-800)]" disabled={busy}>{t("product.scan")}</Button>
            </form>}
          </div>}
          {canEdit && data.status !== "retired" && <details>
            <summary className="cursor-pointer font-semibold">{t("product.actions")}</summary>
            <p className={subtle}>{t("product.catalog")} {t("product.planHint")}</p>
            {!data.exception && data.status === "workshop" &&
              <form className={panel + " mt-3 sm:grid-cols-2"} onSubmit={e => submit(e, "charge", code, version)}>
                <p className={subtle + " sm:col-span-2"}>{t("product.chargeHint")} {t("product.sourceFormat")}</p>
                <label>{t("product.itemCode")}<Input name="itemCode" dir="ltr" pattern="[A-Za-z0-9_\-]+" maxLength={64} required /></label>
                <label>{t("product.sourceLine")}<Input name="sourceLine" dir="ltr" pattern="[A-Za-z0-9_\-]+" maxLength={64} required /></label>
                <label>{t("product.costUnit")}
                  <select name="unit" className="block w-full rounded-md border bg-[var(--color-card)] p-2">
                    <option value="piece">{t("product.piece")}</option>
                    <option value="hour">{t("product.hour")}</option>
                  </select>
                </label>
                <label>{t("product.quantity")}<Input name="quantity" type="number" dir="ltr" min="0.01" max="100000" step="0.01" required /></label>
                <label>{t("product.currency")}
                  <select name="currency" className="block w-full rounded-md border bg-[var(--color-card)] p-2">
                    {["OMR", "USD", "EUR"].map(c => <option key={c} value={c}>{c}</option>)}
                  </select>
                </label>
                <label>{t("product.unitPrice")}<Input name="unitPrice" type="number" dir="ltr" min="0.001" max="1000000" step="0.001" required /></label>
                <Button disabled={busy} type="submit">{t("product.charge")}</Button>
              </form>}
            <div className="grid gap-4 pt-3 sm:grid-cols-2">
            {([
            "classify", "plan", data.exception ? "found" : "missing",
            ...(data.intervalDays ? ["cancelPlan" as const] : []),
            ...(data.status !== "workshop" ? ["move" as const] : []),
            ...(data.holder && !data.exception && data.status === "ready" ? ["transfer" as const] : []),
            ...(!data.exception && !data.holder && data.status === "ready" ? ["retire" as const] : []),
            ...(!data.exception && !data.holder && data.status === "ready" ? ["issue" as const] : []),
            ...(data.holder ? ["checkin" as const] : []),
            ...(data.status === "ready" ? ["preventive" as const, "corrective" as const] : []),
            ...(!data.exception && data.status === "scheduled" && !data.holder ? ["intake" as const] : []),
            ...(!data.exception && data.status === "workshop" ? ["finish" as const] : []),
          ] as const).map(action => (
            <form key={action} className="flex flex-wrap items-end gap-2" onSubmit={e => submit(e, action, code, version)}>
              {action === "plan" && <label>{t("product.interval")}<Input name="intervalDays" type="number" min={1} max={3650} required /></label>}
              {action === "move" && <label>{t("product.location")}<Input name="location" dir="auto" maxLength={160} required /></label>}
              {action === "classify" && <label>{t("product.category")}<Input name="category" dir="auto" maxLength={160} required /></label>}
              {["issue", "transfer", "preventive", "corrective", "finish", "missing", "found", "retire"].includes(action) && <label>
                {action === "issue" ? t("product.holder") : action === "transfer" ? t("product.newHolder")
                  : ["missing", "found", "retire"].includes(action) ? t("product.reason") : t("product.notes")}
                <Input dir="auto" name="text" maxLength={160} required />
              </label>}
              {(action === "plan" || action === "preventive" || action === "corrective") &&
                <label>{t("product.due")}<Input name="due" type="date" required /></label>}
              <Button className="bg-[var(--brand-800)]" disabled={busy} type="submit">{t(`product.${action}` as const)}</Button>
            </form>
          ))}
            </div>
          </details>}
        </article>
      ))}
      {(page > 1 || list.data?.more) && <div className="flex flex-wrap items-center justify-between gap-3">
        <Button variant="outline" disabled={busy || page === 1} onClick={() => setPage(page - 1)}>{t("product.previous")}</Button>
        <span>{t("product.page")} {page}</span>
        <Button variant="outline" disabled={busy || !list.data?.more} onClick={() => setPage(page + 1)}>{t("product.next")}</Button>
      </div>}
      </>}
    </section>
  );
}

function History({ id, unitId, version }: { id: string; unitId: string; version: number }) {
  const { t, i18n } = useTranslation("common");
  const { user } = useAuth();
  const [open, setOpen] = useState(false);
  const [page, setPage] = useState(1);
  const history = useQuery({
    queryKey: ["assets", user?.tenant, user?.id, unitId, id, version, page],
    queryFn: () => getHistory(unitId, id, page), enabled: open, gcTime: 0, retry: false,
  });
  const date = new Intl.DateTimeFormat(i18n.language, { dateStyle: "medium", timeStyle: "short", timeZone: "Asia/Muscat" });
  return <details onToggle={e => setOpen(e.currentTarget.open)}>
    <summary className="cursor-pointer">{t("product.history")} ({version})</summary>
    {open && history.isPending && <p role="status">{t("product.loading")}</p>}
    {history.isError && <p role="alert">{t("product.failure")}</p>}
    {!history.isError && <ol className="grid gap-3 py-3">
      {history.data?.items.map(({ sequence, movement: item }) => (
        <li key={sequence} className={subtle}>
          <strong>{sequence} · {t(`product.${item.action}` as const)}</strong>
          <p>{item.note && item.action !== "transfer" && <><bdi>{item.note}</bdi> · </>}<bdi>{item.location}</bdi>{item.category && <> · <bdi>{item.category}</bdi></>}</p>
          {item.charge && <p>
            <bdi>{item.charge.itemCode}</bdi> · <bdi>{item.charge.sourceLine}</bdi> · {t(item.charge.unit === "piece" ? "product.piece" : "product.hour")} ·{" "}
            <bdi dir="ltr">{item.charge.quantity} × {item.charge.unitPrice} {item.charge.currency}</bdi>
          </p>}
          {item.previousHolder && <p>{t("product.holder")} · <bdi>{item.previousHolder}</bdi></p>}
          {item.action === "transfer" && <p>{t("product.newHolder")} · <bdi>{item.holder ?? item.note}</bdi></p>}
          {item.serviceType && <p>{t(`product.${item.serviceType}` as const)}</p>}
          {item.technician && <p>{t("product.technician")} · <bdi dir="ltr">{item.technician}</bdi></p>}
          {item.due && <p>{t("product.due")} · <bdi>{item.due}</bdi></p>}
          {item.intervalDays && <p>{t("product.interval")} {item.intervalDays}</p>}
          {date.format(new Date(item.at))} · <bdi dir="ltr">{item.actor}</bdi>
        </li>
      ))}
    </ol>}
    {page > 1 && <Button variant="outline" onClick={() => setPage(page - 1)}>{t("product.previous")}</Button>}
    {history.data?.more && <Button variant="outline" onClick={() => setPage(page + 1)}>{t("product.next")}</Button>}
  </details>;
}

function ServiceReport({ id, unitId, version }: { id: string; unitId: string; version: number }) {
  const { user, impersonation } = useAuth();
  const { t, i18n } = useTranslation("common");
  const [open, setOpen] = useState(false);
  const report = useQuery({
    queryKey: ["assets", user?.tenant, user?.id, unitId, "report", id, version, impersonation?.actorUserId],
    queryFn: () => getReport(unitId, id), enabled: open, gcTime: 0, retry: false,
  });
  const data = report.data;
  const date = new Intl.DateTimeFormat(i18n.language, { dateStyle: "medium", timeStyle: "medium", timeZone: "Asia/Muscat" });
  const number = new Intl.NumberFormat(i18n.language, { maximumFractionDigits: 4 });
  return <div className="grid min-w-0 gap-2">
    <Button className="justify-self-start" variant="outline" aria-expanded={open}
      onClick={() => setOpen(!open)}>{t("product.metrics")}</Button>
    {open && (report.isError ? <p role="alert">{t("product.failure")}</p> :
      !data ? <p role="status">{t("product.loading")}</p> :
      !data.complete ? <p role="alert">{t("product.incomplete")}</p> :
      <div className={panel}>
        <p className={subtle}>{t("product.metricsBasis")}</p>
        <p>{date.format(new Date(data.start))} – {date.format(new Date(data.end))}</p>
        <dl className="grid gap-2 sm:grid-cols-3">
          <div><dt>{t("product.custodyHours")}</dt><dd>{number.format(data.custodyHours)}</dd></div>
          <div><dt>{t("product.workshopHours")}</dt><dd>{number.format(data.workshopHours)}</dd></div>
          <div><dt>{t("product.utilization")}</dt><dd>{data.utilization == null ? "—" : number.format(data.utilization)}</dd></div>
          <div><dt>{t("product.completedCorrectiveRepairs")}</dt>
            <dd>{data.completedCorrectiveRepairs == null ? "—" : number.format(data.completedCorrectiveRepairs)}</dd></div>
          <div className="sm:col-span-2"><dt>{t("product.meanCorrectiveRepairHours")}</dt>
            <dd>{data.meanCorrectiveRepairHours == null ? "—" : number.format(data.meanCorrectiveRepairHours)}</dd></div>
        </dl>
        {data.totals && <div>
          <strong>{t("product.serviceCosts")}</strong>
          {data.chargeCount === 0 && <p>{t("product.noCosts")}</p>}
          {Object.entries(data.totals).map(([currency, total]) =>
            <p key={currency}><bdi>{new Intl.NumberFormat(i18n.language, { style: "currency", currency, currencyDisplay: "code" }).format(total)}</bdi></p>)}
        </div>}
        {data.moreIntervals && <p>{t("product.moreIntervals")}</p>}
        <ol className="grid max-h-64 gap-2 overflow-auto">
          {data.intervals.map((interval, index) => <li key={index}>
            <strong>{t(interval.kind === "workshop" ? "product.workshop" : "product.custody")}</strong>{" "}
            {date.format(new Date(interval.start))} – {interval.end ? date.format(new Date(interval.end)) : t("product.ongoing")}
          </li>)}
        </ol>
      </div>)}
  </div>;
}
