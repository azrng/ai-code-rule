// 只读书稿。状态文件单独加锁并原子替换，不覆盖作者的章节、纲要或其他笔记。
import { closeSync, existsSync, lstatSync, mkdirSync, openSync, readFileSync, realpathSync,
  renameSync, statSync, unlinkSync, writeFileSync } from 'node:fs'
import { createHash, randomUUID } from 'node:crypto'
import { isAbsolute, join, relative, resolve, sep } from 'node:path'
import { parseArgs } from 'node:util'
import { ensure, progress, update, validDay, validate } from './serial-state.mjs'

function localDate() {
  const now = new Date()
  return [now.getFullYear(), String(now.getMonth() + 1).padStart(2, '0'), String(now.getDate()).padStart(2, '0')].join('-')
}

function readText(file) {
  return new TextDecoder('utf-8', { fatal: true }).decode(readFileSync(file)).replace(/\r\n?/g, '\n')
}

function body(root, file) {
  ensure(typeof file === 'string' && !isAbsolute(file) && /\.(md|txt)$/i.test(file), '正文须为书目录内的相对 .md 或 .txt 路径')
  const path = realpathSync(resolve(root, file))
  const local = relative(root, path).split(sep).join('/')
  ensure(!isAbsolute(local) && !local.startsWith('../') && !local.startsWith('.fiction-writer/')
    && statSync(path).isFile(), '正文超出书目录或文件类型错误')
  const source = readText(path)
  const chars = Array.from(source.replace(/^\s*#\s+[^\n]*(?:\n|$)/, '').replace(/\s/gu, '')).length
  ensure(chars > 0, '只有标题或正文为空，不能记为完成')
  return { file: local, chars, hash: createHash('sha256').update(source).digest('hex') }
}

function run() {
  const { values, positionals } = parseArgs({
    allowPositionals: true,
    options: { book: { type: 'string' }, date: { type: 'string' }, input: { type: 'string' }, chapter: { type: 'string' } }
  })
  const [action] = positionals
  ensure(positionals.length === 1 && ['status', 'goal', 'record', 'review'].includes(action) && values.book,
    '用法：node serial.mjs status|goal|record|review --book 书目录 [--date YYYY-MM-DD] [--input 文件或 -] [--chapter 章号]')
  const write = action !== 'status'
  ensure(write ? values.input && values.chapter === undefined : values.input === undefined,
    '写入时提供 --input，只有 status 支持 --chapter')
  const root = realpathSync(values.book)
  ensure(statSync(root).isDirectory(), '需要指定作品目录')
  const day = values.date ?? localDate()
  ensure(validDay(day), '日期格式应为 YYYY-MM-DD')
  const dir = join(root, '.fiction-writer')
  const file = join(dir, 'serial.json')
  const lock = join(dir, 'serial.lock')
  const temp = join(dir, randomUUID() + '.tmp')
  const input = write ? JSON.parse(readText(values.input === '-' ? 0 : values.input)) : null
  if (write) mkdirSync(dir, { recursive: true })
  for (const path of [dir, file]) {
    ensure(!lstatSync(path, { throwIfNoEntry: false })?.isSymbolicLink(), '请勿将追踪路径链接到其他位置')
  }
  if (write) closeSync(openSync(lock, 'wx'))
  try {
    const state = existsSync(file) ? JSON.parse(readText(file)) :
      { schema: 1, revision: 0, goals: {}, entries: [], reviewFrom: null }
    validate(state)
    const readBody = name => body(root, name)
    const drift = state.entries.flatMap(row => {
      try {
        const current = readBody(row.file)
        return current.hash === row.hash && current.file === row.file ? [] : [row.number]
      } catch {
        return [row.number]
      }
    })
    if (write) {
      update(state, action, input, day, readBody, drift)
      if (action === 'record' && drift.includes(input.number)) drift.splice(drift.indexOf(input.number), 1)
      writeFileSync(temp, JSON.stringify(state, null, 2) + '\n', { flag: 'wx', mode: 0o600 })
      renameSync(temp, file)
    }
    return progress(state, day, drift, values.chapter)
  } finally {
    if (write) {
      if (existsSync(temp)) unlinkSync(temp)
      unlinkSync(lock)
    }
  }
}

try {
  console.log(JSON.stringify(run(), null, 2))
} catch (error) {
  console.error(error.code === 'EEXIST' ? '有写入锁，请确认其他会话是否仍在更新，勿并发记账。' : error.message)
  process.exitCode = 1
}
