// 每章仅保存定稿变化，进度、人物和待回收伏笔从章节顺序重新计算。
export function ensure(condition, message) {
  if (!condition) throw new Error(message)
}

const positive = value => Number.isSafeInteger(value) && value > 0
const object = value => value !== null && typeof value === 'object' && !Array.isArray(value)
const text = value => typeof value === 'string' && value.trim().length > 0

export function validDay(value) {
  if (typeof value !== 'string' || !/^\d{4}-\d\d-\d\d$/.test(value)) return false
  const time = Date.parse(value)
  return Number.isFinite(time) && new Date(time).toISOString().slice(0, 10) === value
}

function validateGoal(goal) {
  ensure(object(goal) && (positive(goal.chapters) || positive(goal.chars)), '请提供当天的章节数或字符数目标')
  for (const key of ['chapters', 'chars']) {
    ensure(!(key in goal) || positive(goal[key]), key + ' 需要是正整数')
  }
}

function validateChapter(row) {
  ensure(object(row) && positive(row.number), '章节编号需要是正整数')
  for (const key of ['volume', 'file', 'summary', 'scene']) {
    ensure(text(row[key]), '第' + row.number + '章缺少 ' + key)
  }
  ensure(Array.isArray(row.next) && row.next.every(text), 'next 应为下章承诺列表，完结可填空数组')
  ensure(object(row.characters) && Object.entries(row.characters).every(([k, v]) => text(k) && text(v)),
    'characters 应按人物名记录最新状态与知情范围')
  ensure(Array.isArray(row.events) && row.events.every(e => object(e) && text(e.truth) && text(e.reader)),
    'events 每项都需要 truth 和 reader')
  ensure(object(row.threads), 'threads 应按伏笔编号记录变化')
  for (const [id, item] of Object.entries(row.threads)) {
    ensure(text(id) && (item === null || (object(item) && text(item.note)
      && (item.due === undefined || positive(item.due)))), '伏笔格式不正确：' + id)
  }
  ensure(positive(row.chars) && /^[a-f0-9]{64}$/.test(row.hash), '正文统计或校验信息缺失')
}

export function validate(state) {
  ensure(object(state) && state.schema === 1 && Number.isSafeInteger(state.revision) && state.revision >= 0
    && Array.isArray(state.entries) && object(state.goals), '连载记录格式或版本不匹配，请保留原文件并核实')
  for (const [day, goal] of Object.entries(state.goals)) {
    ensure(validDay(day), '日更日期无效')
    validateGoal(goal)
  }
  const open = new Map()
  const people = new Map()
  const paths = new Set()
  let last = 0
  for (const row of state.entries) {
    validateChapter(row)
    ensure(row.day === null ? !last : validDay(row.day) && row.number === last + 1, '章号不连续或完成日期无效')
    ensure(!paths.has(row.file), '多个章节共用了同一正文文件')
    paths.add(row.file)
    last = row.number
    for (const [name, info] of Object.entries(row.characters)) people.set(name, { number: last, info })
    for (const [id, item] of Object.entries(row.threads)) {
      if (item === null) {
        ensure(open.delete(id), '第' + last + '章回收了未登记的伏笔：' + id)
      } else {
        open.set(id, { ...item, since: open.get(id)?.since ?? last })
      }
    }
  }
  ensure(state.reviewFrom === null || (positive(state.reviewFrom) && state.reviewFrom <= last), '待复核章号无效')
  return { open, people }
}

export function update(state, action, input, day, readBody, drift) {
  ensure(object(input) && input.revision === state.revision, '进度版本已变化或未填 revision，请重新查询后合并')
  if (action === 'goal') {
    const { revision, ...goal } = input
    ensure(Object.keys(goal).every(k => ['chars', 'chapters'].includes(k)), '目标只接受 chapters 和 chars')
    validateGoal(goal)
    state.goals[day] = goal
  } else if (action === 'review') {
    ensure(state.reviewFrom && !drift.length && input.through === state.entries.at(-1).number,
      '请先核实受影响的后文并同步变动，through 填已核对到的最新章号')
    state.reviewFrom = null
  } else {
    const { mode = 'append', revision, ...fields } = input
    const entries = state.entries
    const last = entries.at(-1)?.number ?? 0
    const index = entries.findIndex(row => row.number === fields.number)
    if (mode === 'revise') {
      ensure(index >= 0, '没有对应的已记录章节')
      if (fields.number < last) state.reviewFrom = Math.min(state.reviewFrom ?? last, fields.number + 1)
    } else if (mode === 'seed') {
      ensure(!last, '只有首次接手旧稿才能设置起点')
    } else {
      ensure(mode === 'append' && fields.number === last + 1, '请按顺序登记下一章，修改已记章节须用 revise')
      ensure(!state.reviewFrom && !drift.length, '已有正文变动或后文待复核，先处理再续写')
    }
    const row = {
      characters: {}, events: [], threads: {}, ...fields, ...readBody(fields.file),
      day: mode === 'revise' ? entries[index].day : mode === 'seed' ? null : day
    }
    if (index >= 0) entries[index] = row
    else entries.push(row)
  }
  state.revision++
  validate(state)
}

export function progress(state, day, drift, chapter) {
  const { open, people } = validate(state)
  const entries = state.entries
  const latest = entries.at(-1)
  const next = (latest?.number ?? 0) + 1
  const today = entries.filter(row => row.day === day)
  const done = { chapters: today.length, chars: today.reduce((n, row) => n + row.chars, 0) }
  const goal = state.goals[day] ?? {}
  const remaining = Object.fromEntries(Object.keys(goal).map(key => [key, Math.max(0, goal[key] - done[key])]))
  const result = { revision: state.revision, next, drift, reviewFrom: state.reviewFrom,
    daily: { day, goal, done, remaining, numbers: today.map(row => row.number) } }
  if (chapter !== undefined) {
    const entry = entries.find(row => row.number === Number(chapter))
    ensure(entry, '未找到指定章节')
    return { ...result, entry }
  }
  // 旧稿起点只代表最后一章，不能据此推断整卷的字数。
  const volumes = []
  for (const row of entries) {
    if (volumes.at(-1)?.name !== row.volume) {
      volumes.push({ name: row.volume, first: row.number, chars: 0, partial: row.day === null && row.number > 1 })
    }
    const volume = volumes.at(-1)
    volume.last = row.number
    volume.chars += row.chars
  }
  return {
    ...result, volumes, latest: latest ?? null,
    recent: entries.slice(-3).map(({ number, summary }) => ({ number, summary })),
    characters: Object.fromEntries(people),
    openThreads: Object.fromEntries(open),
    dueByNext: [...open].filter(([, item]) => item.due <= next).map(([id]) => id)
  }
}
