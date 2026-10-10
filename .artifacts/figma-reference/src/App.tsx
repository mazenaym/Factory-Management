import { useMemo, useState } from "react"

type Page = "home" | "incoming" | "operations" | "outgoing" | "accounts" | "workers" | "reports"
type IconName = "home" | "in" | "factory" | "out" | "wallet" | "users" | "chart" | "plus" | "search" | "bell" | "chevron" | "more" | "calendar" | "scale" | "money" | "box" | "trend" | "alert" | "check" | "filter" | "arrow" | "settings" | "menu" | "x" | "trash" | "print" | "download"

const iconPaths: Record<IconName, JSX.Element> = {
  home: (
    <>
      <path d="m3 11 9-8 9 8" />
      <path d="M5 10v10h14V10M9 20v-6h6v6" />
    </>
  ),
  in: (
    <>
      <path d="M4 5h16v14H4z" />
      <path d="M8 9h8M12 3v10m-3-3 3 3 3-3" />
    </>
  ),
  factory: (
    <>
      <path d="M3 21V9l6 3V9l6 3V5h6v16z" />
      <path d="M7 17h2m4 0h2m4 0h2" />
    </>
  ),
  out: (
    <>
      <path d="M4 5h16v14H4z" />
      <path d="M8 9h8m-4 4V3m-3 3 3-3 3 3" />
    </>
  ),
  wallet: (
    <>
      <path d="M3 6h16a2 2 0 0 1 2 2v11H5a2 2 0 0 1-2-2z" />
      <path d="M3 8V5a2 2 0 0 1 2-2h12v3m1 6h3" />
    </>
  ),
  users: (
    <>
      <circle cx="9" cy="8" r="4" />
      <path d="M2 21a7 7 0 0 1 14 0m0-16a4 4 0 0 1 0 7m2 3a6 6 0 0 1 4 6" />
    </>
  ),
  chart: (
    <>
      <path d="M4 20V10m6 10V4m6 16v-7m5 7H2" />
    </>
  ),
  plus: <path d="M12 5v14M5 12h14" />,
  search: (
    <>
      <circle cx="11" cy="11" r="7" />
      <path d="m20 20-4-4" />
    </>
  ),
  bell: (
    <>
      <path d="M18 8a6 6 0 0 0-12 0c0 7-3 7-3 9h18c0-2-3-2-3-9" />
      <path d="M10 21h4" />
    </>
  ),
  chevron: <path d="m9 18 6-6-6-6" />,
  more: (
    <>
      <circle cx="5" cy="12" r="1" />
      <circle cx="12" cy="12" r="1" />
      <circle cx="19" cy="12" r="1" />
    </>
  ),
  calendar: (
    <>
      <rect x="3" y="5" width="18" height="16" rx="2" />
      <path d="M16 3v4M8 3v4M3 10h18" />
    </>
  ),
  scale: (
    <>
      <path d="M12 3v18M5 6h14M5 6l-3 7h6zm14 0-3 7h6zM8 21h8" />
    </>
  ),
  money: (
    <>
      <rect x="3" y="5" width="18" height="14" rx="2" />
      <circle cx="12" cy="12" r="3" />
      <path d="M7 9H6m12 6h-1" />
    </>
  ),
  box: (
    <>
      <path d="m4 7 8-4 8 4v10l-8 4-8-4z" />
      <path d="m4 7 8 4 8-4m-8 4v10" />
    </>
  ),
  trend: (
    <>
      <path d="m3 17 6-6 4 4 8-9" />
      <path d="M15 6h6v6" />
    </>
  ),
  alert: (
    <>
      <path d="M12 3 2 21h20z" />
      <path d="M12 9v5m0 3v.1" />
    </>
  ),
  check: <path d="m5 12 4 4L19 6" />,
  filter: <path d="M3 5h18l-7 8v6l-4 2v-8z" />,
  arrow: <path d="M19 12H5m6-6-6 6 6 6" />,
  settings: (
    <>
      <circle cx="12" cy="12" r="3" />
      <path d="M19 13.5a7 7 0 0 0 0-3l2-1.5-2-3.5-2.4 1a8 8 0 0 0-2.6-1.5L13.7 2h-4l-.3 3A8 8 0 0 0 7 6.5l-2.5-1L2.5 9l2.5 1.5a7 7 0 0 0 0 3L2.5 15l2 3.5 2.5-1a8 8 0 0 0 2.4 1.5l.3 3h4l.3-3a8 8 0 0 0 2.6-1.5l2.4 1 2-3.5z" />
    </>
  ),
  menu: <path d="M4 7h16M4 12h16M4 17h16" />,
  x: <path d="m6 6 12 12M18 6 6 18" />,
  trash: (
    <>
      <path d="M4 7h16M9 7V4h6v3m3 0-1 14H7L6 7" />
      <path d="M10 11v6m4-6v6" />
    </>
  ),
  print: (
    <>
      <path d="M6 9V3h12v6M6 18H4a2 2 0 0 1-2-2v-5a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v5a2 2 0 0 1-2 2h-2" />
      <path d="M6 14h12v7H6z" />
    </>
  ),
  download: (
    <>
      <path d="M12 3v12m-5-5 5 5 5-5" />
      <path d="M5 21h14" />
    </>
  ),
}

function Icon({ name, size = 20 }: { name: IconName size?: number }) {
  return (
    <svg
      className="icon"
      width={size}
      height={size}
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.8"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden
    >
      {iconPaths[name]}
    </svg>
  )
}

function Button({
  children,
  variant = "primary",
  icon,
  onClick,
  className = "",
}: {
  children: React.ReactNode
  variant?: "primary" | "secondary" | "ghost" | "danger"
  icon?: IconName
  onClick?: () => void
  className?: string
}) {
  return (
    <button className={`btn btn-${variant} ${className}`} onClick={onClick}>
      {icon && <Icon name={icon} size={18} />}
      <span>{children}</span>
    </button>
  )
}

function Field({
  label,
  value,
  placeholder,
  type = "text",
  suffix,
}: {
  label?: string
  value?: string
  placeholder?: string
  type?: string
  suffix?: string
}) {
  return (
    <label className="field">
      {label && <span className="field-label">{label}</span>}
      <span className="input-wrap">
        <input type={type} defaultValue={value} placeholder={placeholder} />
        {suffix && <b>{suffix}</b>}
      </span>
    </label>
  )
}

function SelectField({
  label,
  value,
  children,
}: {
  label?: string
  value?: string
  children?: React.ReactNode
}) {
  return (
    <label className="field">
      {label && <span className="field-label">{label}</span>}
      <span className="input-wrap">
        <select defaultValue={value}>
          {children || (
            <>
              <option>{value}</option>
            </>
          )}
        </select>
        <Icon name="chevron" size={15} />
      </span>
    </label>
  )
}

function Heading({
  title,
  subtitle,
  action,
}: {
  title: string
  subtitle?: string
  action?: React.ReactNode
}) {
  return (
    <div className="page-heading">
      <div>
        <h1>{title}</h1>
        {subtitle && <p>{subtitle}</p>}
      </div>
      {action}
    </div>
  )
}

function Badge({
  children,
  tone = "neutral",
}: {
  children: React.ReactNode
  tone?: "success" | "warning" | "danger" | "info" | "neutral"
}) {
  return <span className={`badge badge-${tone}`}>{children}</span>
}

function Card({
  children,
  className = "",
}: {
  children: React.ReactNode
  className?: string
}) {
  return <section className={`card ${className}`}>{children}</section>
}

function CardHeader({
  title,
  hint,
  action,
}: {
  title: string
  hint?: string
  action?: React.ReactNode
}) {
  return (
    <div className="card-header">
      <div>
        <h2>{title}</h2>
        {hint && <p>{hint}</p>}
      </div>
      {action}
    </div>
  )
}

const nav: { key: Page label: string icon: IconName }[] = [
  { key: "home", label: "الرئيسية", icon: "home" },
  { key: "incoming", label: "الوارد", icon: "in" },
  { key: "operations", label: "التشغيل", icon: "factory" },
  { key: "outgoing", label: "الصادر", icon: "out" },
  { key: "accounts", label: "الحسابات", icon: "wallet" },
  { key: "workers", label: "العمال", icon: "users" },
  { key: "reports", label: "التقارير", icon: "chart" },
]

const pageNames: Record<Page, string> = Object.fromEntries(
  nav.map((n) => [n.key, n.label]),
) as Record<Page, string>

function Sidebar({
  page,
  setPage,
  open,
  setOpen,
}: {
  page: Page
  setPage: (p: Page) => void
  open: boolean
  setOpen: (v: boolean) => void
}) {
  return (
    <aside className={`sidebar ${open ? "open" : ""}`}>
      <div className="brand">
        <div className="brand-mark">
          <Icon name="factory" size={22} />
        </div>
        <div>
          <strong>إدارة المصنع</strong>
          <span>مصنع النور للبلاستيك</span>
        </div>
        <button className="mobile-close" onClick={() => setOpen(false)}>
          <Icon name="x" />
        </button>
      </div>
      <nav className="nav-list">
        {nav.map((item) => (
          <button
            key={item.key}
            className={`nav-item ${page === item.key ? "active" : ""}`}
            onClick={() => {
              setPage(item.key)
              setOpen(false)
            }}
          >
            <Icon name={item.icon} />
            <span>{item.label}</span>
            {page === item.key && <i />}
          </button>
        ))}
      </nav>
      <div className="sidebar-bottom">
        <button className="nav-item">
          <Icon name="settings" />
          <span>الإعدادات والمزيد</span>
          <Icon name="chevron" size={16} />
        </button>
        <div className="user-card">
          <div className="avatar">م</div>
          <div>
            <strong>محمود السيد</strong>
            <span>صاحب المصنع</span>
          </div>
          <Icon name="more" size={17} />
        </div>
      </div>
    </aside>
  )
}

const stats = [
  {
    label: "مبيعات الشهر",
    value: "٣٨٤,٥٠٠",
    unit: "ج.م",
    icon: "trend" as IconName,
    tone: "blue",
    delta: "+١٢٪ عن الشهر السابق",
  },
  {
    label: "مشتريات الشهر",
    value: "٢١٨,٧٥٠",
    unit: "ج.م",
    icon: "in" as IconName,
    tone: "teal",
    delta: "٢٤ نقلة وارد",
  },
  {
    label: "مصروفات الشهر",
    value: "٤٦,٢٠٠",
    unit: "ج.م",
    icon: "wallet" as IconName,
    tone: "amber",
    delta: "تشغيل وعمالة",
  },
  {
    label: "الربح المحقق",
    value: "١١٩,٥٥٠",
    unit: "ج.م",
    icon: "money" as IconName,
    tone: "green",
    delta: "+٨.٤٪ هذا الشهر",
  },
]

function Dashboard({ go }: { go: (p: Page) => void }) {
  const actions: {
    label: string
    hint: string
    icon: IconName
    page: Page
  }[] = [
    { label: "سجّل وارد", hint: "نقلة أو خامات", icon: "in", page: "incoming" },
    {
      label: "كمّل تشغيل دفعة",
      hint: "٤ دفعات منتظرة",
      icon: "factory",
      page: "operations",
    },
    { label: "سجّل بيع", hint: "بيع وتحصيل معًا", icon: "out", page: "outgoing" },
    {
      label: "سجّل مصروف",
      hint: "في أقل من دقيقة",
      icon: "wallet",
      page: "accounts",
    },
    {
      label: "حصّل أو سدّد",
      hint: "عميل أو مورد",
      icon: "money",
      page: "accounts",
    },
  ]
  return (
    <div className="page">
      <Heading
        title="صباح الخير يا أستاذ محمود"
        subtitle="ابدأ شغلك من هنا، أو راجع اللي محتاج تدخل فيه النهاردة"
        action={
          <Button variant="secondary" icon="calendar">
            هذا الشهر
          </Button>
        }
      />
      <div className="section-label">تعمل إيه دلوقتي؟</div>
      <div className="quick-actions">
        {actions.map((a, i) => (
          <button
            key={a.label}
            onClick={() => go(a.page)}
            className={`quick-action ${i === 0 ? "featured" : ""}`}
          >
            <span>
              <Icon name={a.icon} />
            </span>
            <p>
              <b>{a.label}</b>
              <small>{a.hint}</small>
            </p>
            <Icon name="arrow" size={17} />
          </button>
        ))}
      </div>
      <div className="today-focus">
        <span className="focus-icon">
          <Icon name="alert" size={18} />
        </span>
        <div>
          <b>الأهم النهاردة</b>
          <p>شيك بـ ٤٥,٠٠٠ ج.م مستحق بكرة، ودفعة متوقفة في الفرز من ٤ أيام.</p>
        </div>
        <Button variant="secondary" onClick={() => go("accounts")}>
          راجع المطلوب
        </Button>
      </div>
      <div className="stats-grid">
        {stats.map((s) => (
          <Card key={s.label} className="stat-card">
            <div className={`stat-icon ${s.tone}`}>
              <Icon name={s.icon} />
            </div>
            <div className="stat-copy">
              <span>{s.label}</span>
              <strong>
                {s.value} <small>{s.unit}</small>
              </strong>
              <em>{s.delta}</em>
            </div>
          </Card>
        ))}
      </div>
      <div className="dashboard-grid">
        <Card className="inventory-card">
          <CardHeader
            title="المخزون الحالي"
            hint="آخر تحديث منذ ٥ دقائق"
            action={
              <button className="link-btn" onClick={() => go("operations")}>
                عرض المخزون <Icon name="arrow" size={15} />
              </button>
            }
          />
          <div className="inventory-total">
            <div>
              <span>إجمالي المخزون</span>
              <strong>
                ٨٧,٤٢٠ <small>كجم</small>
              </strong>
            </div>
            <div className="donut">
              <span>
                ٨٧٫٤
                <br />
                <small>طن</small>
              </span>
            </div>
          </div>
          <div className="stock-bars">
            {[
              ["خامات لم تُفرز", "٢٨,٤٢٠", "32", "raw"],
              ["تحت التشغيل", "٢١,٨٠٠", "25", "process"],
              ["جاهز للبيع", "٣٧,٢٠٠", "43", "ready"],
            ].map((r) => (
              <div className="stock-row" key={r[0]}>
                <div>
                  <span className={`dot ${r[3]}`} />
                  <b>{r[0]}</b>
                  <strong>{r[1]} كجم</strong>
                </div>
                <div className="bar">
                  <i className={r[3]} style={{ width: `${r[2]}%` }} />
                </div>
              </div>
            ))}
          </div>
        </Card>
        <Card className="alerts-card">
          <CardHeader
            title="تنبيهات مهمة"
            action={<Badge tone="danger">٤ تنبيهات</Badge>}
          />
          <div className="alert-list">
            <Alert
              icon="money"
              tone="danger"
              title="شيك مستحق غدًا"
              meta="شركة الأمل · ٤٥,٠٠٠ ج.م"
            />
            <Alert
              icon="calendar"
              tone="warning"
              title="قسط جمعية بعد ٣ أيام"
              meta="جمعية التجار · ١٥,٠٠٠ ج.م"
            />
            <Alert
              icon="alert"
              tone="warning"
              title="مديونية متأخرة ١٢ يوم"
              meta="مصنع الرواد · ٣٢,٥٠٠ ج.م"
            />
            <Alert
              icon="factory"
              tone="info"
              title="دفعة متوقفة في الفرز"
              meta="دفعة #و-٢٤٠٦١١ · منذ ٤ أيام"
            />
          </div>
        </Card>
      </div>
      <div className="balance-strip">
        <div>
          <span className="balance-icon receive">
            <Icon name="arrow" />
          </span>
          <p>
            لينا عند العملاء
            <strong>
              ١٤٢,٧٥٠ <small>ج.م</small>
            </strong>
          </p>
          <Badge tone="warning">من ٨ عملاء</Badge>
        </div>
        <div>
          <span className="balance-icon pay">
            <Icon name="arrow" />
          </span>
          <p>
            علينا للموردين
            <strong>
              ٩٨,٢٠٠ <small>ج.م</small>
            </strong>
          </p>
          <Badge tone="neutral">إلى ٥ موردين</Badge>
        </div>
        <Button variant="secondary" onClick={() => go("accounts")}>
          فتح الحسابات
        </Button>
      </div>
      <Card>
        <CardHeader
          title="آخر ما تم تسجيله"
          hint="للتأكد إن كل شغل النهاردة اتسجّل"
          action={
            <button className="link-btn">
              عرض الكل <Icon name="arrow" size={15} />
            </button>
          }
        />
        <ActivityTable />
      </Card>
    </div>
  )
}

function Alert({
  icon,
  tone,
  title,
  meta,
}: {
  icon: IconName
  tone: string
  title: string
  meta: string
}) {
  return (
    <div className="alert-item">
      <span className={`alert-icon ${tone}`}>
        <Icon name={icon} size={18} />
      </span>
      <div>
        <b>{title}</b>
        <span>{meta}</span>
      </div>
      <Icon name="chevron" size={16} />
    </div>
  )
}

function ActivityTable() {
  const rows = [
    [
      "وارد جديد",
      "شركة الوفاء",
      "٣,٢٠٠ كجم · الشنبر الأخضر",
      "منذ ١٢ دقيقة",
      "success",
    ],
    ["تشغيل كسارة", "دفعة #و-٢٤٠٦١٠", "ناتج ١,٨٤٠ كجم", "منذ ساعة", "info"],
    ["عملية بيع", "مصنع الرواد", "٧٦,٨٠٠ ج.م", "منذ ساعتين", "success"],
    ["مصروف مسجل", "صيانة كسارة", "٢,٥٠٠ ج.م", "أمس، ٤:٢٠ م", "warning"],
  ]
  return (
    <div className="table-wrap">
      <table>
        <thead>
          <tr>
            <th>العملية</th>
            <th>الطرف / المرجع</th>
            <th>التفاصيل</th>
            <th>الوقت</th>
            <th />
          </tr>
        </thead>
        <tbody>
          {rows.map((r) => (
            <tr key={r[0] + r[1]}>
              <td>
                <Badge tone={r[4] as "success"}>{r[0]}</Badge>
              </td>
              <td>
                <b>{r[1]}</b>
              </td>
              <td>{r[2]}</td>
              <td className="muted">{r[3]}</td>
              <td>
                <Icon name="chevron" size={15} />
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

function Toolbar({
  placeholder = "ابحث بالاسم أو الرقم...",
  children,
}: {
  placeholder?: string
  children?: React.ReactNode
}) {
  return (
    <div className="toolbar">
      <label className="search">
        <Icon name="search" size={18} />
        <input placeholder={placeholder} />
      </label>
      <div className="toolbar-actions">
        {children}
        <Button variant="secondary" icon="filter">
          تصفية
        </Button>
      </div>
    </div>
  )
}

function Incoming() {
  const [create, setCreate] = useState(false)
  if (create) return <PurchaseForm onBack={() => setCreate(false)} />
  const rows = [
    [
      "#و-٢٤٠٦١٧",
      "شركة الوفاء",
      "١٧ يونيو ٢٠٢٤",
      "٣,٢٠٠",
      "٦٨,٨٠٠",
      "مدفوع",
      "success",
    ],
    [
      "#و-٢٤٠٦١٦",
      "الحاج رمضان",
      "١٦ يونيو ٢٠٢٤",
      "٤,٧٥٠",
      "١٠١,٥٠٠",
      "متبقي ٣١,٥٠٠",
      "warning",
    ],
    [
      "#و-٢٤٠٦١٥",
      "مخزن السلام",
      "١٤ يونيو ٢٠٢٤",
      "٢,١٠٠",
      "٤٣,٢٠٠",
      "مدفوع",
      "success",
    ],
    [
      "#و-٢٤٠٦١٤",
      "شركة النيل",
      "١٢ يونيو ٢٠٢٤",
      "٥,٦٤٠",
      "١١٨,٤٠٠",
      "جزئي",
      "info",
    ],
    [
      "#و-٢٤٠٦١٣",
      "أولاد رزق",
      "١٠ يونيو ٢٠٢٤",
      "١,٨٥٠",
      "٣٧,٩٢٥",
      "غير مدفوع",
      "danger",
    ],
  ]
  return (
    <div className="page">
      <Heading
        title="الوارد"
        subtitle="سجّل المشتريات وتابع النقلات والمدفوعات"
        action={
          <Button icon="plus" onClick={() => setCreate(true)}>
            إضافة وارد جديد
          </Button>
        }
      />
      <div className="mini-stats">
        <MiniStat label="إجمالي وارد الشهر" value="٢٤,٨٥٠ كجم" icon="scale" />
        <MiniStat label="قيمة المشتريات" value="٢١٨,٧٥٠ ج.م" icon="money" />
        <MiniStat label="المتبقي للموردين" value="٩٨,٢٠٠ ج.م" icon="wallet" />
      </div>
      <Card>
        <Toolbar placeholder="ابحث برقم الوارد أو اسم المورد...">
          <SelectField value="كل الموردين" />
          <SelectField value="يونيو ٢٠٢٤" />
        </Toolbar>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>رقم الوارد</th>
                <th>المورد</th>
                <th>التاريخ</th>
                <th>الوزن (كجم)</th>
                <th>الإجمالي (ج.م)</th>
                <th>حالة الدفع</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {rows.map((r) => (
                <tr key={r[0]}>
                  <td>
                    <a>{r[0]}</a>
                  </td>
                  <td>
                    <b>{r[1]}</b>
                  </td>
                  <td>{r[2]}</td>
                  <td>{r[3]}</td>
                  <td>
                    <b>{r[4]}</b>
                  </td>
                  <td>
                    <Badge tone={r[6] as "success"}>{r[5]}</Badge>
                  </td>
                  <td>
                    <button className="icon-btn">
                      <Icon name="more" />
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <Pagination total="عرض ١–٥ من ٢٤ وارد" />
      </Card>
    </div>
  )
}

function PurchaseForm({ onBack }: { onBack: () => void }) {
  const [saved, setSaved] = useState(false)
  const [rows, setRows] = useState([1, 2])
  if (saved)
    return (
      <SuccessState
        title="تم حفظ الوارد بنجاح"
        text="تم إنشاء الدفعة #و-٢٤٠٦١٨ وإضافة الكميات للمخزون."
        onBack={onBack}
      />
    )
  return (
    <div className="page form-page">
      <button className="back-link" onClick={onBack}>
        <Icon name="arrow" size={17} /> الرجوع إلى الوارد
      </button>
      <Heading
        title="إضافة وارد جديد"
        subtitle="سجّل بيانات النقلة والخامات والمدفوع في خطوة واحدة"
      />
      <Card>
        <CardHeader
          title="النقلة جاية من مين؟"
          hint="ابدأ بالمورد والتاريخ، والباقي اختياري"
        />
        <div className="form-grid quick-form-grid">
          <Field label="تاريخ الوارد" value="١٧ / ٠٦ / ٢٠٢٤" />
          <SelectField label="المورد" value="شركة الوفاء" />
          <div className="party-context">
            <span>حساب المورد الحالي</span>
            <strong>له عندنا ٣١,٥٠٠ ج.م</strong>
            <small>آخر شراء: ٢١٫٢٥ ج.م / كجم</small>
          </div>
        </div>
        <button className="advanced-link">
          إضافة رقم النقلة أو ملاحظات <Icon name="chevron" size={15} />
        </button>
      </Card>
      <Card>
        <CardHeader
          title="الخامات الواردة"
          hint="يمكنك إضافة أكثر من صنف في نفس النقلة"
          action={
            <Button
              variant="secondary"
              icon="plus"
              onClick={() => setRows([...rows, Date.now()])}
            >
              إضافة صنف
            </Button>
          }
        />
        <div className="line-items">
          <div className="line-head">
            <span>الصنف</span>
            <span>الوزن بالكيلو</span>
            <span>سعر الكيلو</span>
            <span>الإجمالي</span>
            <span />
          </div>
          {rows.map((r, i) => (
            <div className="line-row" key={r}>
              <SelectField value={i === 0 ? "الشنبر الأخضر" : "الشكاير"} />
              <Field value={i === 0 ? "٣,٢٠٠" : "١,١٥٠"} suffix="كجم" />
              <Field value={i === 0 ? "٢١٫٥٠" : "١٧٫٠٠"} suffix="ج.م" />
              <strong>{i === 0 ? "٦٨,٨٠٠" : "١٩,٥٥٠"} ج.م</strong>
              <button
                className="icon-btn danger"
                onClick={() => setRows(rows.filter((x) => x !== r))}
              >
                <Icon name="trash" size={17} />
              </button>
            </div>
          ))}
        </div>
      </Card>
      <Card className="payment-card">
        <div className="purchase-totals">
          <div>
            <span>إجمالي الوزن</span>
            <strong>
              ٤,٣٥٠ <small>كجم</small>
            </strong>
          </div>
          <div>
            <span>إجمالي قيمة الوارد</span>
            <strong>
              ٨٨,٣٥٠ <small>ج.م</small>
            </strong>
          </div>
        </div>
        <div className="payment-fields">
          <Field label="المدفوع الآن" value="٥٠,٠٠٠" suffix="ج.م" />
          <div className="remaining">
            <span>المتبقي للمورد</span>
            <strong>٣٨,٣٥٠ ج.م</strong>
          </div>
          <Button icon="check" onClick={() => setSaved(true)}>
            حفظ وإنشاء الدفعة
          </Button>
        </div>
      </Card>
      <p className="save-help">
        بعد الحفظ ستظهر الدفعة تلقائيًا في «بانتظار الفرز» ويمكنك بدء تشغيلها
        فورًا.
      </p>
    </div>
  )
}

function MiniStat({
  label,
  value,
  icon,
}: {
  label: string
  value: string
  icon: IconName
}) {
  return (
    <Card className="mini-stat">
      <span>
        <Icon name={icon} />
      </span>
      <div>
        <p>{label}</p>
        <strong>{value}</strong>
      </div>
    </Card>
  )
}

function Operations() {
  const [batch, setBatch] = useState(false)
  const [operation, setOperation] = useState(false)
  if (operation) return <OperationForm onBack={() => setOperation(false)} />
  if (batch)
    return (
      <BatchDetail
        onBack={() => setBatch(false)}
        onContinue={() => setOperation(true)}
      />
    )
  const columns = [
    {
      title: "بانتظار الفرز",
      count: 4,
      tone: "amber",
      cards: [
        ["#و-٢٤٠٦١٧", "شركة الوفاء", "٣,٢٠٠ كجم"],
        ["#و-٢٤٠٦١٤", "شركة النيل", "٥,٦٤٠ كجم"],
      ],
    },
    {
      title: "جاهز للكسارة",
      count: 3,
      tone: "blue",
      cards: [
        ["#ف-٢٤٠٦١٢-١", "شنبر أخضر", "٢,٤٨٠ كجم"],
        ["#ف-٢٤٠٦١١-٢", "شنبر رصاصي", "١,٩٢٠ كجم"],
      ],
    },
    {
      title: "جاهز للخرازة",
      count: 2,
      tone: "purple",
      cards: [["#ك-٢٤٠٦٠٩", "مجروش أخضر", "١,٨٤٠ كجم"]],
    },
    {
      title: "جاهز للبيع",
      count: 8,
      tone: "green",
      cards: [
        ["#خ-٢٤٠٦٠٦", "خرز أخضر", "١,٧٦٠ كجم"],
        ["#خ-٢٤٠٦٠٥", "خرز رصاصي", "٢,١١٠ كجم"],
      ],
    },
  ]
  return (
    <div className="page">
      <Heading
        title="التشغيل"
        subtitle="كل دفعة قدامك في مرحلتها الحالية، واضغط «كمّل التشغيل» للخطوة التالية"
      />
      <Toolbar placeholder="ابحث برقم الدفعة أو الصنف...">
        <Button variant="secondary" icon="box">
          عرض المخزون
        </Button>
      </Toolbar>
      <div className="kanban">
        {columns.map((c) => (
          <div className="kanban-col" key={c.title}>
            <div className="kanban-head">
              <div>
                <span className={`dot ${c.tone}`} />
                <b>{c.title}</b>
              </div>
              <Badge>{c.count}</Badge>
            </div>
            {c.cards.map((x, i) => (
              <Card className="batch-card" key={x[0]}>
                <div className="batch-top">
                  <a>{x[0]}</a>
                  <button className="icon-btn">
                    <Icon name="more" />
                  </button>
                </div>
                <h3>{x[1]}</h3>
                <div className="batch-meta">
                  <span>
                    <Icon name="scale" size={15} />
                    {x[2]}
                  </span>
                  <span>
                    <Icon name="calendar" size={15} />
                    {i ? "منذ ٣ أيام" : "اليوم"}
                  </span>
                </div>
                <div className="batch-cost">
                  <span>تكلفة الكيلو</span>
                  <b>{i ? "٢٤٫٨٠" : "٢٢٫٤٠"} ج.م</b>
                </div>
                <Button
                  variant={c.tone === "green" ? "secondary" : "primary"}
                  onClick={() => setBatch(true)}
                >
                  {c.tone === "green" ? "عرض الدفعة" : "كمّل التشغيل"}
                </Button>
              </Card>
            ))}
          </div>
        ))}
      </div>
    </div>
  )
}

const stages = ["وارد", "فرز", "كسارة", "خرازة", "جاهز للبيع"]
function Stepper({ current = 1 }: { current?: number }) {
  return (
    <div className="stepper">
      {stages.map((s, i) => (
        <div
          className={`step ${
            i < current ? "done" : i === current ? "current" : ""
          }`}
          key={s}
        >
          <span>{i < current ? <Icon name="check" size={16} /> : i + 1}</span>
          <b>{s}</b>
          {i < stages.length - 1 && <i />}
        </div>
      ))}
    </div>
  )
}

function BatchDetail({
  onBack,
  onContinue,
}: {
  onBack: () => void
  onContinue: () => void
}) {
  return (
    <div className="page">
      <button className="back-link" onClick={onBack}>
        <Icon name="arrow" size={17} /> الرجوع للتشغيل
      </button>
      <Heading
        title="دفعة #و-٢٤٠٦١٧"
        subtitle="الشنبر الأخضر · وارد من شركة الوفاء"
        action={<Button onClick={onContinue}>ابدأ الفرز</Button>}
      />
      <Card className="journey">
        <CardHeader title="رحلة الدفعة" hint="المرحلة الحالية: بانتظار الفرز" />
        <Stepper current={1} />
      </Card>
      <div className="detail-grid">
        <Card>
          <CardHeader title="بيانات الدفعة" />
          <dl className="details">
            <div>
              <dt>تاريخ الدخول</dt>
              <dd>١٧ يونيو ٢٠٢٤</dd>
            </div>
            <div>
              <dt>المورد / المصدر</dt>
              <dd>شركة الوفاء</dd>
            </div>
            <div>
              <dt>الوزن الأصلي</dt>
              <dd>٣,٢٠٠ كجم</dd>
            </div>
            <div>
              <dt>الوزن المتاح</dt>
              <dd>٣,٢٠٠ كجم</dd>
            </div>
            <div>
              <dt>تكلفة الخامة</dt>
              <dd>٦٨,٨٠٠ ج.م</dd>
            </div>
            <div>
              <dt>تكلفة الكيلو</dt>
              <dd>٢١٫٥٠ ج.م</dd>
            </div>
          </dl>
        </Card>
        <Card>
          <CardHeader title="ملخص التكلفة" />
          <div className="cost-summary">
            <div>
              <span>شراء الخامة</span>
              <b>٦٨,٨٠٠ ج.م</b>
            </div>
            <div>
              <span>مصاريف مرتبطة</span>
              <b>٢,٨٨٠ ج.م</b>
            </div>
            <div className="total">
              <span>إجمالي التكلفة حتى الآن</span>
              <strong>٧١,٦٨٠ ج.م</strong>
            </div>
            <small>التكلفة الحالية للكيلو: ٢٢٫٤٠ ج.م</small>
          </div>
        </Card>
      </div>
      <Card>
        <CardHeader title="الخطوة المطلوبة الآن" />
        <div className="empty-row">
          <span className="empty-icon">
            <Icon name="factory" />
          </span>
          <div>
            <b>الدفعة جاهزة لبدء الفرز</b>
            <p>سجّل نواتج الفرز والهالك علشان تتابع التكلفة بدقة.</p>
          </div>
          <Badge tone="warning">بانتظار التنفيذ</Badge>
        </div>
      </Card>
    </div>
  )
}

function OperationForm({ onBack }: { onBack: () => void }) {
  return (
    <div className="page form-page">
      <button className="back-link" onClick={onBack}>
        <Icon name="arrow" size={17} /> الرجوع لتفاصيل الدفعة
      </button>
      <Heading
        title="تسجيل عملية فرز"
        subtitle="دفعة #و-٢٤٠٦١٧ · الوزن المتاح ٣,٢٠٠ كجم"
      />
      <Card className="operation-context">
        <div className="operation-batch">
          <span className="stat-icon amber">
            <Icon name="factory" />
          </span>
          <div>
            <small>أنت تكمل رحلة</small>
            <b>دفعة #و-٢٤٠٦١٧ — الشنبر الأخضر</b>
          </div>
        </div>
        <Stepper current={1} />
      </Card>
      <Card>
        <CardHeader
          title="بيانات الفرز"
          hint="الوزن المتاح مكتوب تلقائيًا من الدفعة"
        />
        <div className="form-grid three">
          <Field label="تاريخ العملية" value="١٧ / ٠٦ / ٢٠٢٤" />
          <Field label="الكمية الداخلة" value="٣,٢٠٠" suffix="كجم" />
          <Field label="تكلفة التشغيل" value="١,٢٠٠" suffix="ج.م" />
        </div>
      </Card>
      <Card>
        <CardHeader
          title="نواتج الفرز"
          hint="سجّل كل الأصناف الناتجة من الفرز"
          action={
            <Button variant="secondary" icon="plus">
              إضافة ناتج
            </Button>
          }
        />
        <div className="line-items">
          <div className="line-head sort">
            <span>الصنف الناتج</span>
            <span>الوزن الناتج</span>
            <span />
          </div>
          <div className="line-row sort">
            <SelectField value="شنبر أخضر - درجة أولى" />
            <Field value="٢,٥٥٠" suffix="كجم" />
            <button className="icon-btn danger">
              <Icon name="trash" size={17} />
            </button>
          </div>
          <div className="line-row sort">
            <SelectField value="شنبر أخضر - درجة ثانية" />
            <Field value="٤٢٠" suffix="كجم" />
            <button className="icon-btn danger">
              <Icon name="trash" size={17} />
            </button>
          </div>
        </div>
        <div className="waste-grid">
          <Field label="هالك قابل للبيع" value="١٨٠" suffix="كجم" />
          <Field label="هالك تالف" value="٥٠" suffix="كجم" />
          <Field label="ملاحظات" placeholder="ملاحظة اختيارية" />
        </div>
      </Card>
      <Card className="reconciliation">
        <CardHeader title="مراجعة الأوزان" />
        <div className="recon-values">
          <div>
            <span>إجمالي الداخل</span>
            <b>٣,٢٠٠ كجم</b>
          </div>
          <div>
            <span>إجمالي الناتج</span>
            <b>٢,٩٧٠ كجم</b>
          </div>
          <div>
            <span>الهالك</span>
            <b>٢٣٠ كجم</b>
          </div>
          <div className="balanced">
            <span>الفرق</span>
            <b>
              <Icon name="check" size={16} /> ٠ كجم — موزون
            </b>
          </div>
        </div>
        <div className="operation-submit">
          <span>بعد الحفظ ستظهر النواتج تلقائيًا في «جاهز للكسارة».</span>
          <Button icon="check">احفظ وكمّل رحلة الدفعة</Button>
        </div>
      </Card>
    </div>
  )
}

function Outgoing() {
  const [create, setCreate] = useState(false)
  if (create) return <SaleForm onBack={() => setCreate(false)} />
  const rows = [
    [
      "#ص-٢٤٠٦١٧",
      "مصنع الرواد",
      "١٧ يونيو",
      "٢,٤٠٠",
      "٧٦,٨٠٠",
      "٥٠,٠٠٠",
      "٢٦,٨٠٠",
      "جزئي",
      "warning",
    ],
    [
      "#ص-٢٤٠٦١٦",
      "شركة مكة",
      "١٥ يونيو",
      "١,٨٠٠",
      "٦١,٢٠٠",
      "٦١,٢٠٠",
      "٠",
      "مدفوع",
      "success",
    ],
    [
      "#ص-٢٤٠٦١٥",
      "أولاد سالم",
      "١٣ يونيو",
      "٣,١٢٠",
      "٩٢,٦٠٠",
      "٠",
      "٩٢,٦٠٠",
      "آجل",
      "danger",
    ],
  ]
  return (
    <div className="page">
      <Heading
        title="الصادر والمبيعات"
        subtitle="سجّل المبيعات وتابع تحصيل كل فاتورة"
        action={
          <Button icon="plus" onClick={() => setCreate(true)}>
            إضافة صادر جديد
          </Button>
        }
      />
      <div className="mini-stats">
        <MiniStat label="مبيعات الشهر" value="٣٨٤,٥٠٠ ج.م" icon="trend" />
        <MiniStat label="الكميات المباعة" value="١٢,٨٤٠ كجم" icon="scale" />
        <MiniStat label="متبقي عند العملاء" value="١٤٢,٧٥٠ ج.م" icon="wallet" />
      </div>
      <Card>
        <Toolbar placeholder="ابحث برقم الفاتورة أو العميل...">
          <SelectField value="كل الحالات" />
          <SelectField value="يونيو ٢٠٢٤" />
        </Toolbar>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>الفاتورة</th>
                <th>العميل</th>
                <th>التاريخ</th>
                <th>الكمية</th>
                <th>الإجمالي</th>
                <th>المحصل</th>
                <th>المتبقي</th>
                <th>الحالة</th>
              </tr>
            </thead>
            <tbody>
              {rows.map((r) => (
                <tr key={r[0]}>
                  <td>
                    <a>{r[0]}</a>
                  </td>
                  <td>
                    <b>{r[1]}</b>
                  </td>
                  {r.slice(2, 7).map((x, i) => (
                    <td key={i}>{x}</td>
                  ))}
                  <td>
                    <Badge tone={r[8] as "success"}>{r[7]}</Badge>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </Card>
    </div>
  )
}

function SaleForm({ onBack }: { onBack: () => void }) {
  return (
    <div className="page form-page">
      <button className="back-link" onClick={onBack}>
        <Icon name="arrow" size={17} /> الرجوع للصادر
      </button>
      <Heading
        title="إضافة صادر جديد"
        subtitle="سجّل البيع والتحصيل معًا — المخزون يُسحب تلقائيًا بالأقدم"
      />
      <Card>
        <CardHeader
          title="بتبيع لمين؟"
          hint="اختر العميل والتاريخ، وسجّل التحصيل في نفس الخطوة"
        />
        <div className="form-grid quick-form-grid">
          <SelectField label="العميل" value="مصنع الرواد" />
          <Field label="تاريخ البيع" value="١٧ / ٠٦ / ٢٠٢٤" />
          <div className="party-context warning">
            <span>على العميل حاليًا</span>
            <strong>٣٢,٥٠٠ ج.م</strong>
            <small>آخر بيع: ٣١٫٥٠ ج.م / كجم</small>
          </div>
        </div>
        <button className="advanced-link">
          إضافة ملاحظات <Icon name="chevron" size={15} />
        </button>
      </Card>
      <Card>
        <CardHeader
          title="الأصناف المباعة"
          action={
            <Button variant="secondary" icon="plus">
              إضافة صنف
            </Button>
          }
        />
        <div className="line-items sale">
          <div className="line-head">
            <span>الصنف</span>
            <span>الوزن</span>
            <span>سعر الكيلو</span>
            <span>الإجمالي</span>
            <span />
          </div>
          <div className="line-row">
            <div>
              <SelectField value="خرز أخضر" />
              <small className="availability">
                <i /> متاح ٦,٤٢٠ كجم
              </small>
            </div>
            <Field value="٢,٤٠٠" suffix="كجم" />
            <Field value="٣٢٫٠٠" suffix="ج.م" />
            <strong>٧٦,٨٠٠ ج.م</strong>
            <button className="icon-btn danger">
              <Icon name="trash" size={17} />
            </button>
          </div>
        </div>
        <button className="advanced-link">
          اختيار الدفعات يدويًا <Icon name="chevron" size={15} />
        </button>
      </Card>
      <Card className="payment-card">
        <div className="purchase-totals">
          <div>
            <span>إجمالي الفاتورة</span>
            <strong>
              ٧٦,٨٠٠ <small>ج.م</small>
            </strong>
          </div>
        </div>
        <div className="payment-fields">
          <Field label="المحصل الآن" value="٥٠,٠٠٠" suffix="ج.م" />
          <div className="remaining">
            <span>المتبقي على العميل</span>
            <strong>٢٦,٨٠٠ ج.م</strong>
          </div>
          <Button icon="check">حفظ الصادر</Button>
        </div>
      </Card>
    </div>
  )
}

const accountTabs = [
  "نظرة عامة",
  "العملاء",
  "الموردين",
  "المصاريف",
  "الشيكات",
  "الجمعيات",
]
function Accounts() {
  const [tab, setTab] = useState("نظرة عامة")
  const [expense, setExpense] = useState(false)
  return (
    <div className="page">
      <Heading
        title="الحسابات"
        subtitle="اعرف بسهولة مين له فلوس ومين عليه فلوس"
        action={
          <Button icon="plus" onClick={() => setExpense(!expense)}>
            تحصيل أو سداد
          </Button>
        }
      />
      <Tabs items={accountTabs} active={tab} setActive={setTab} />
      {expense ? (
        <ExpenseForm close={() => setExpense(false)} />
      ) : tab === "نظرة عامة" ? (
        <AccountsOverview setTab={setTab} />
      ) : (
        <AccountsList tab={tab} />
      )}
    </div>
  )
}

function Tabs({
  items,
  active,
  setActive,
}: {
  items: string[]
  active: string
  setActive: (x: string) => void
}) {
  return (
    <div className="tabs">
      {items.map((x) => (
        <button
          className={active === x ? "active" : ""}
          onClick={() => setActive(x)}
          key={x}
        >
          {x}
        </button>
      ))}
    </div>
  )
}
function AccountsOverview({ setTab }: { setTab: (x: string) => void }) {
  return (
    <>
      <div className="money-explainer">
        <div>
          <span>فلوس لينا</span>
          <strong>١٤٢,٧٥٠ ج.م</strong>
        </div>
        <b>−</b>
        <div>
          <span>فلوس علينا</span>
          <strong>٩٨,٢٠٠ ج.م</strong>
        </div>
        <b>=</b>
        <div className="net">
          <span>الفرق لصالحنا</span>
          <strong>٤٤,٥٥٠ ج.م</strong>
        </div>
        <small>ده فرق المديونيات فقط، مش ربح المصنع.</small>
      </div>
      <div className="stats-grid accounts-stats">
        {[
          ["مطلوب من العملاء", "١٤٢,٧٥٠ ج.م", "trend", "green"],
          ["مطلوب للموردين", "٩٨,٢٠٠ ج.م", "wallet", "red"],
          ["تحصيلات الشهر", "٢٤١,٧٥٠ ج.م", "in", "blue"],
          ["مدفوعات الشهر", "١٨٧,٤٠٠ ج.م", "out", "amber"],
        ].map((x) => (
          <Card className="stat-card" key={x[0]}>
            <div className={`stat-icon ${x[3]}`}>
              <Icon name={x[2] as IconName} />
            </div>
            <div className="stat-copy">
              <span>{x[0]}</span>
              <strong>{x[1]}</strong>
            </div>
          </Card>
        ))}
      </div>
      <div className="detail-grid">
        <Card>
          <CardHeader
            title="أكبر أرصدة العملاء"
            action={
              <button className="link-btn" onClick={() => setTab("العملاء")}>
                عرض الكل
              </button>
            }
          />
          <AccountRows
            data={[
              ["مصنع الرواد", "٣٢,٥٠٠", "متأخر ١٢ يوم"],
              ["شركة مكة", "٢٨,٨٠٠", "مستحق قريبًا"],
              ["أولاد سالم", "٢٦,٤٥٠", "ضمن المدة"],
            ]}
          />
        </Card>
        <Card>
          <CardHeader title="التزامات قريبة" />
          <div className="alert-list">
            <Alert
              icon="money"
              tone="danger"
              title="شيك شركة الأمل"
              meta="غدًا · ٤٥,٠٠٠ ج.م"
            />
            <Alert
              icon="calendar"
              tone="warning"
              title="جمعية التجار"
              meta="بعد ٣ أيام · ١٥,٠٠٠ ج.م"
            />
            <Alert
              icon="wallet"
              tone="info"
              title="دفعة للحاج رمضان"
              meta="٢٠ يونيو · ٣١,٥٠٠ ج.م"
            />
          </div>
        </Card>
      </div>
    </>
  )
}
function AccountRows({ data }: { data: string[][] }) {
  return (
    <div className="account-rows">
      {data.map((x, i) => (
        <div key={x[0]}>
          <span className="avatar small">{x[0][0]}</span>
          <p>
            <b>{x[0]}</b>
            <small>{x[2]}</small>
          </p>
          <strong>{x[1]} ج.م</strong>
          <Icon name="chevron" size={15} />
        </div>
      ))}
    </div>
  )
}
function AccountsList({ tab }: { tab: string }) {
  if (tab === "الشيكات")
    return (
      <Card>
        <CardHeader title="الشيكات" />
        <Toolbar placeholder="ابحث برقم الشيك أو الطرف..." />
        <SimpleTable
          headers={[
            "رقم الشيك",
            "الطرف",
            "القيمة",
            "تاريخ الاستحقاق",
            "الحالة",
          ]}
          rows={[
            ["١٢٨٤٥", "شركة الأمل", "٤٥,٠٠٠ ج.م", "١٨ يونيو", "مستحق"],
            ["١٢٨٤١", "مصنع الرواد", "٣٢,٠٠٠ ج.م", "٢٤ يونيو", "قيد الانتظار"],
            ["١٢٨٣٢", "شركة مكة", "٢٠,٠٠٠ ج.م", "١٢ يونيو", "تم الصرف"],
          ]}
        />
      </Card>
    )
  if (tab === "الجمعيات")
    return (
      <Card>
        <CardHeader
          title="الجمعيات"
          action={<Button icon="plus">إضافة جمعية</Button>}
        />
        <SimpleTable
          headers={[
            "اسم الجمعية",
            "القسط الشهري",
            "تاريخ الدفع",
            "عدد الأقساط",
            "المدفوع",
            "المتبقي",
            "موعد الدور",
          ]}
          rows={[
            [
              "جمعية التجار",
              "١٥,٠٠٠ ج.م",
              "٢٠ من الشهر",
              "٨ / ١٢",
              "١٢٠,٠٠٠",
              "٦٠,٠٠٠",
              "سبتمبر ٢٠٢٤",
            ],
            [
              "جمعية المصانع",
              "١٠,٠٠٠ ج.م",
              "٥ من الشهر",
              "٣ / ١٠",
              "٣٠,٠٠٠",
              "٧٠,٠٠٠",
              "ديسمبر ٢٠٢٤",
            ],
          ]}
        />
      </Card>
    )
  if (tab === "المصاريف")
    return (
      <Card>
        <CardHeader
          title="مصاريف الشهر"
          action={<Button icon="plus">تسجيل مصروف</Button>}
        />
        <SimpleTable
          headers={["التاريخ", "نوع المصروف", "البيان", "مرتبط بـ", "المبلغ"]}
          rows={[
            [
              "١٧ يونيو",
              "صيانة",
              "صيانة سكينة الكسارة",
              "دفعة #ك-٢٤٠٦١٠",
              "٢,٥٠٠ ج.م",
            ],
            [
              "١٦ يونيو",
              "نقل",
              "نقل وارد شركة الوفاء",
              "وارد #٢٤٠٦١٧",
              "١,٨٠٠ ج.م",
            ],
            [
              "١٥ يونيو",
              "كهرباء",
              "فاتورة كهرباء المصنع",
              "مصروف عام",
              "١٢,٤٥٠ ج.م",
            ],
          ]}
        />
      </Card>
    )
  const title = tab === "العملاء" ? "حسابات العملاء" : "حسابات الموردين"
  return (
    <Card>
      <CardHeader title={title} />
      <Toolbar />
      <SimpleTable
        headers={[
          tab === "العملاء" ? "العميل" : "المورد",
          "إجمالي التعامل",
          "المدفوع / المحصل",
          "الرصيد",
          "آخر حركة",
        ]}
        rows={[
          ["مصنع الرواد", "١٨٤,٨٠٠", "١٥٢,٣٠٠", "٣٢,٥٠٠", "١٧ يونيو"],
          ["شركة مكة", "١٢١,٢٠٠", "٩٢,٤٠٠", "٢٨,٨٠٠", "١٥ يونيو"],
          ["أولاد سالم", "٩٦,٤٥٠", "٧٠,٠٠٠", "٢٦,٤٥٠", "١٣ يونيو"],
        ]}
      />
    </Card>
  )
}
function ExpenseForm({ close }: { close: () => void }) {
  return (
    <Card className="expense-panel">
      <CardHeader
        title="تسجيل مصروف سريع"
        hint="سجّل المصروف في أقل من دقيقة"
        action={
          <button className="icon-btn" onClick={close}>
            <Icon name="x" />
          </button>
        }
      />
      <div className="form-grid four">
        <SelectField label="نوع المصروف" value="صيانة" />
        <Field label="المبلغ" placeholder="٠٫٠٠" suffix="ج.م" />
        <Field label="التاريخ" value="١٧ / ٠٦ / ٢٠٢٤" />
        <Field label="ملاحظات" placeholder="اكتب بيانًا مختصرًا" />
      </div>
      <div className="form-footer">
        <button className="advanced-link">
          ربط المصروف بدفعة أو عملية تشغيل
        </button>
        <Button icon="check">حفظ المصروف</Button>
      </div>
    </Card>
  )
}

const workerTabs = ["العمال", "حضور اليوم", "السلف", "أجور الأسبوع"]
function Workers() {
  const [tab, setTab] = useState("حضور اليوم")
  const names = [
    "أحمد فتحي",
    "محمد سيد",
    "رمضان علي",
    "حسن محمود",
    "شريف جمال",
    "صبري كامل",
  ]
  return (
    <div className="page">
      <Heading
        title="العمال"
        subtitle="الحضور والسلف وأجور الأسبوع بشكل بسيط"
        action={<Button icon="plus">إضافة عامل</Button>}
      />
      <Tabs items={workerTabs} active={tab} setActive={setTab} />
      {tab === "حضور اليوم" ? (
        <Card>
          <CardHeader
            title="حضور اليوم — الاثنين ١٧ يونيو"
            hint="علّم الحضور لكل العمال مرة واحدة"
            action={<Badge tone="success">٥ من ٦ حضروا</Badge>}
          />
          <div className="attendance">
            <div className="attendance-head">
              <span>العامل</span>
              <span>الحالة</span>
              <span>ساعات إضافية</span>
              <span>ملاحظات</span>
            </div>
            {names.map((n, i) => (
              <div className="attendance-row" key={n}>
                <div>
                  <span className="avatar small">{n[0]}</span>
                  <b>{n}</b>
                </div>
                <div className="toggle-group">
                  <button className={i !== 4 ? "on" : ""}>حاضر</button>
                  <button className={i === 4 ? "absent" : ""}>غائب</button>
                </div>
                <Field value={i === 1 ? "٢" : "٠"} suffix="ساعة" />
                <Field placeholder="ملاحظة..." />
              </div>
            ))}
          </div>
          <div className="form-footer">
            <span className="muted">آخر حفظ تلقائي: الآن</span>
            <Button icon="check">حفظ حضور اليوم</Button>
          </div>
        </Card>
      ) : tab === "أجور الأسبوع" ? (
        <Payroll />
      ) : (
        <Card>
          <CardHeader title={tab} />
          <SimpleTable
            headers={["العامل", "التاريخ", "البيان", "المبلغ", "الحالة"]}
            rows={[
              [
                "أحمد فتحي",
                "١٦ يونيو",
                "سلفة شخصية",
                "١,٠٠٠ ج.م",
                "تُخصم من الأجر",
              ],
              ["محمد سيد", "١٢ يونيو", "سلفة", "٥٠٠ ج.م", "تُخصم من الأجر"],
            ]}
          />
        </Card>
      )}
    </div>
  )
}
function Payroll() {
  return (
    <Card>
      <CardHeader
        title="أجور الأسبوع"
        hint="من السبت ١٥ يونيو إلى الخميس ٢٠ يونيو"
        action={<Badge tone="warning">مسودة</Badge>}
      />
      <SimpleTable
        headers={[
          "العامل",
          "الأجر الأساسي",
          "خصم الغياب",
          "الإضافي",
          "السلف",
          "الصافي",
        ]}
        rows={[
          ["أحمد فتحي", "٢,١٠٠", "٠", "٢٥٠", "١,٠٠٠", "١,٣٥٠"],
          ["محمد سيد", "١,٨٠٠", "٠", "١٨٠", "٥٠٠", "١,٤٨٠"],
          ["رمضان علي", "١,٨٠٠", "٣٠٠", "١٢٠", "٠", "١,٦٢٠"],
          ["حسن محمود", "١,٦٥٠", "٠", "٠", "٠", "١,٦٥٠"],
        ]}
      />
      <div className="payroll-total">
        <span>إجمالي أجور الأسبوع</span>
        <strong>٦,١٠٠ ج.م</strong>
        <Button icon="check">اعتماد أجور الأسبوع</Button>
      </div>
    </Card>
  )
}

function Reports() {
  const [batchView, setBatchView] = useState(false)
  if (batchView) return <BatchProfit onBack={() => setBatchView(false)} />
  return (
    <div className="page">
      <Heading
        title="الربحية"
        subtitle="الإجابة الواضحة على أهم سؤال: اشتريت وصرفت وبعت بكام؟"
        action={
          <>
            <Button variant="secondary" icon="download">
              تصدير
            </Button>
          </>
        }
      />
      <div className="report-filter">
        <Field label="من" value="١ / ٦ / ٢٠٢٤" />
        <Field label="إلى" value="٣٠ / ٦ / ٢٠٢٤" />
        <SelectField label="الصنف" value="كل الأصناف" />
        <SelectField label="المورد" value="كل الموردين" />
        <Button icon="filter">عرض التقرير</Button>
      </div>
      <Card className="hero-profit">
        <div>
          <Badge tone="success">المصنع كسبان هذا الشهر</Badge>
          <p>المكسب بعد الخامة والتشغيل وكل مصاريف المصنع</p>
          <strong>
            ٩١,٣٥٠ <small>ج.م</small>
          </strong>
          <span>من مبيعات قيمتها ٣٨٤,٥٠٠ ج.م</span>
        </div>
        <div className="profit-question">
          <span>الشغل ده كسبني كام؟</span>
          <b>من كل ١٠٠ ج.م مبيعات، الصافي</b>
          <strong>٢٣٫٨ ج.م ربح</strong>
        </div>
      </Card>
      <div className="profit-insight">
        <span className="focus-icon">
          <Icon name="trend" size={18} />
        </span>
        <div>
          <b>الخلاصة اللي تساعدك تاخد قرار</b>
          <p>
            الشنبر الأخضر أعلى صنف في المكسب، وهامشه ٢٤٫٤٪. سعر بيعه زاد أسرع من
            تكلفة شرائه.
          </p>
        </div>
        <Badge tone="success">أفضل أداء</Badge>
      </div>
      <div className="profit-metrics">
        {[
          ["بعت بكام؟", "٣٨٤,٥٠٠"],
          ["الخامة المباعة كلفت كام؟", "٢١٨,٧٥٠"],
          ["الربح قبل مصاريف المصنع", "١٣٧,٥٥٠"],
          ["مصاريف المصنع", "٤٦,٢٠٠"],
          ["صافي المكسب", "٩١,٣٥٠"],
        ].map((x, i) => (
          <div className={i === 4 ? "highlight" : ""} key={x[0]}>
            <span>{x[0]}</span>
            <strong>
              {x[1]} <small>ج.م</small>
            </strong>
            {i < 4 && <Icon name="chevron" size={16} />}
          </div>
        ))}
      </div>
      <div className="report-grid">
        <Card>
          <CardHeader
            title="الربحية حسب الصنف"
            hint="الأصناف المباعة خلال الفترة"
          />
          <SimpleTable
            headers={[
              "الصنف",
              "الكمية المباعة",
              "متوسط البيع",
              "تكلفة الكيلو",
              "الربح",
              "هامش الربح",
            ]}
            rows={[
              [
                "الشنبر الأخضر",
                "٥,٨٤٠ كجم",
                "٣٢٫٠٠",
                "٢٤٫٢٠",
                "٤٥,٥٥٢",
                "٢٤٫٤٪",
              ],
              [
                "الشنبر الرصاصي",
                "٣,٤٥٠ كجم",
                "٢٩٫٥٠",
                "٢٣٫٨٠",
                "١٩,٦٦٥",
                "١٩٫٣٪",
              ],
              ["الشكاير", "٣,٥٥٠ كجم", "٢٤٫٠٠", "١٨٫٦٠", "١٩,١٧٠", "٢٢٫٥٪"],
            ]}
          />
        </Card>
        <Card className="price-card">
          <CardHeader title="تغير متوسط الأسعار" hint="مقارنة بالشهر السابق" />
          {[
            ["سعر الشراء", "٢١٫٨٠", "+٣٫٢٪"],
            ["تكلفة المنتج", "٢٤٫٢٠", "+١٫٨٪"],
            ["سعر البيع", "٣١٫٤٠", "+٥٫٤٪"],
          ].map((x, i) => (
            <div className="price-row" key={x[0]}>
              <span>{x[0]}</span>
              <b>{x[1]} ج.م</b>
              <em className={i === 1 ? "warn" : ""}>{x[2]}</em>
            </div>
          ))}
          <div className="spark-bars">
            {[32, 48, 39, 62, 58, 73, 68, 84, 77, 92].map((x, i) => (
              <i key={i} style={{ height: `${x}%` }} />
            ))}
          </div>
        </Card>
      </div>
      <Card>
        <CardHeader
          title="ربحية الدفعات"
          hint="الربح المحقق فقط من الكمية التي تم بيعها"
          action={
            <button className="link-btn" onClick={() => setBatchView(true)}>
              فتح تقرير الدفعات <Icon name="arrow" size={15} />
            </button>
          }
        />
        <SimpleTable
          headers={[
            "رقم الدفعة",
            "الصنف",
            "تكلفة الخامة",
            "مصاريف التشغيل",
            "المباع",
            "إيراد البيع",
            "الربح المحقق",
            "المخزون المتبقي",
          ]}
          rows={[
            [
              "#و-٢٤٠٦٠٦",
              "شنبر أخضر",
              "٦٨,٨٠٠",
              "٨,٤٠٠",
              "٢,٨٥٠ كجم",
              "٩١,٢٠٠",
              "١٩,٤٥٠",
              "٧٢٠ كجم",
            ],
            [
              "#و-٢٤٠٦٠٢",
              "شنبر رصاصي",
              "٥٤,٢٠٠",
              "٦,٧٥٠",
              "٢,١٠٠ كجم",
              "٦١,٩٥٠",
              "١٣,٢٠٠",
              "٤٨٠ كجم",
            ],
          ]}
        />
      </Card>
    </div>
  )
}

function BatchProfit({ onBack }: { onBack: () => void }) {
  return (
    <div className="page">
      <button className="back-link" onClick={onBack}>
        <Icon name="arrow" size={17} /> الرجوع للتقارير
      </button>
      <Heading
        title="ربحية الدفعة #و-٢٤٠٦٠٦"
        subtitle="شنبر أخضر · شركة الوفاء · دخلت ٦ يونيو ٢٠٢٤"
        action={
          <Button variant="secondary" icon="print">
            طباعة
          </Button>
        }
      />
      <Card className="journey">
        <Stepper current={4} />
      </Card>
      <div className="profit-metrics batch-profit">
        {[
          ["اشتريت الخامة بكام؟", "٦٨,٨٠٠"],
          ["صرفت عليها كام؟", "٨,٤٠٠"],
          ["بعت منها بكام؟", "٩١,٢٠٠"],
          ["كسبت منها كام؟", "١٩,٤٥٠"],
        ].map((x, i) => (
          <div className={i === 3 ? "highlight" : ""} key={x[0]}>
            <span>{x[0]}</span>
            <strong>
              {x[1]} <small>ج.م</small>
            </strong>
          </div>
        ))}
      </div>
      <div className="detail-grid">
        <Card>
          <CardHeader title="حركة الكميات" />
          <dl className="details">
            <div>
              <dt>الوزن الأصلي</dt>
              <dd>٣,٥٧٠ كجم</dd>
            </div>
            <div>
              <dt>الكمية المنتجة</dt>
              <dd>٣,٣٨٠ كجم</dd>
            </div>
            <div>
              <dt>الكمية المباعة</dt>
              <dd>٢,٨٥٠ كجم</dd>
            </div>
            <div>
              <dt>المتبقي بالمخزون</dt>
              <dd>٥٣٠ كجم</dd>
            </div>
          </dl>
        </Card>
        <Card>
          <CardHeader title="المخزون غير المباع" />
          <div className="inventory-value">
            <Icon name="box" size={28} />
            <div>
              <span>قيمة المخزون المتبقي</span>
              <strong>١٢,٧٢٠ ج.م</strong>
              <p>لا يُحسب كخسارة حتى يتم بيعه</p>
            </div>
          </div>
        </Card>
      </div>
      <Card>
        <CardHeader title="تفاصيل حساب الربح" />
        <SimpleTable
          headers={["البيان", "الكمية", "سعر / تكلفة الكيلو", "الإجمالي"]}
          rows={[
            ["مبيعات خرز أخضر", "٢,٨٥٠ كجم", "٣٢٫٠٠", "٩١,٢٠٠ ج.م"],
            ["تكلفة الكمية المباعة", "٢,٨٥٠ كجم", "٢٥٫١٨", "٧١,٧٥٠ ج.م"],
            ["الربح المحقق", "", "", "١٩,٤٥٠ ج.م"],
          ]}
        />
      </Card>
    </div>
  )
}

function SimpleTable({
  headers,
  rows,
}: {
  headers: string[]
  rows: string[][]
}) {
  return (
    <div className="table-wrap">
      <table>
        <thead>
          <tr>
            {headers.map((h) => (
              <th key={h}>{h}</th>
            ))}
          </tr>
        </thead>
        <tbody>
          {rows.map((r, i) => (
            <tr key={i}>
              {r.map((c, j) => (
                <td key={j} className={j === 0 ? "strong" : ""}>
                  {c}
                  {j === r.length - 1 && headers[j] === "الحالة" ? (
                    <Badge
                      tone={
                        c === "مستحق"
                          ? "danger"
                          : c === "تم الصرف"
                            ? "success"
                            : "warning"
                      }
                    >
                      {c}
                    </Badge>
                  ) : null}
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
function Pagination({ total }: { total: string }) {
  return (
    <div className="pagination">
      <span>{total}</span>
      <div>
        <button disabled>
          <Icon name="chevron" size={15} />
        </button>
        <button className="active">١</button>
        <button>٢</button>
        <button>٣</button>
        <button>
          <Icon name="chevron" size={15} />
        </button>
      </div>
    </div>
  )
}
function SuccessState({
  title,
  text,
  onBack,
}: {
  title: string
  text: string
  onBack: () => void
}) {
  return (
    <div className="page success-page">
      <Card>
        <span className="success-mark">
          <Icon name="check" size={34} />
        </span>
        <h1>{title}</h1>
        <p>{text}</p>
        <div>
          <Button onClick={onBack}>العودة إلى الوارد</Button>
          <Button variant="secondary" icon="print">
            طباعة الإيصال
          </Button>
        </div>
      </Card>
    </div>
  )
}

export default function App() {
  const [page, setPage] = useState<Page>("home")
  const [menuOpen, setMenuOpen] = useState(false)
  const Current = useMemo(
    () =>
      ({
        home: Dashboard,
        incoming: Incoming,
        operations: Operations,
        outgoing: Outgoing,
        accounts: Accounts,
        workers: Workers,
        reports: Reports,
      })[page],
    [page],
  )
  return (
    <div className="app" dir="rtl">
      <Sidebar
        page={page}
        setPage={setPage}
        open={menuOpen}
        setOpen={setMenuOpen}
      />
      <main className="main">
        <header className="topbar">
          <button className="menu-btn" onClick={() => setMenuOpen(true)}>
            <Icon name="menu" />
          </button>
          <div className="crumb">
            <span>إدارة المصنع</span>
            <Icon name="chevron" size={14} />
            <b>{pageNames[page]}</b>
          </div>
          <div className="top-actions">
            <button className="icon-btn notify">
              <Icon name="bell" />
              <i />
            </button>
            <span className="today">
              <Icon name="calendar" size={17} /> الاثنين، ١٧ يونيو
            </span>
          </div>
        </header>
        <Current go={setPage} />
      </main>
      {menuOpen && (
        <div className="overlay" onClick={() => setMenuOpen(false)} />
      )}
    </div>
  )
}
