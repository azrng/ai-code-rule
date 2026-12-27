import assert from 'node:assert/strict'
import { execFile, spawnSync } from 'node:child_process'
import { existsSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import test from 'node:test'
import { fileURLToPath } from 'node:url'
import { promisify } from 'node:util'

const cli = fileURLToPath(new URL('../../skills/writing-skills/fiction-writer/scripts/serial.mjs', import.meta.url))
const day = '2026-12-27'
const tomorrow = '2026-12-28'

function book(t) {
  const root = mkdtempSync(join(tmpdir(), '连载 测试-'))
  t.after(() => rmSync(root, { recursive: true, force: true }))
  const save = (file, content) => writeFileSync(join(root, file), content)
  const state = join(root, '.fiction-writer', 'serial.json')
  const chapter = (number, revision, extra = {}) => ({
    revision, number, file: number + '.md', volume: '第一卷', scene: '周六，车站',
    summary: '确认箱子不在原处', next: ['寻找值班员'], ...extra
  })
  for (const n of [1, 2, 3, 7, 8]) save(n + '.md', '# 第' + n + '章\r\n\r\n车 站。🌙')
  function run(action, input, date = day, error, args = []) {
    const result = spawnSync(process.execPath, [cli, action, '--book', root, '--date', date, ...args,
      ...(input ? ['--input', '-'] : [])], { encoding: 'utf8', input: JSON.stringify(input) })
    if (error) {
      assert.equal(result.status, 1)
      assert.match(result.stderr, error)
      return
    }
    assert.equal(result.status, 0, result.stderr)
    return JSON.parse(result.stdout)
  }
  return { root, save, state, chapter, run }
}

test('查进度不建档，今日目标、改目标、跨日、换卷与伏笔回收', t => {
  const { state, chapter, run } = book(t)
  assert.equal(run('status').next, 1)
  assert.equal(existsSync(state), false)
  run('goal', { revision: 0, chapters: 2, chars: 10 })
  const first = run('record', chapter(1, 1, {
    threads: { F1: { note: '谁取了箱子', due: 2 } },
    characters: { 阿遥: '只知道箱子被取走' },
    events: [{ truth: '舅舅取走', reader: '只知道时间' }]
  }))
  assert.deepEqual(first.daily.remaining, { chapters: 1, chars: 6 })
  assert.deepEqual(first.dueByNext, ['F1'])
  assert.deepEqual(run('goal', { revision: 2, chapters: 1 }).daily.remaining, { chapters: 0 })
  const second = run('record', chapter(2, 3, { threads: { F1: null }, volume: '第二卷' }), tomorrow)
  assert.deepEqual(second.daily.numbers, [2])
  assert.deepEqual(second.daily.goal, {})
  assert.equal(second.latest.volume, '第二卷')
  assert.deepEqual(second.volumes.map(v => [v.name, v.first, v.last, v.chars]),
    [['第一卷', 1, 1, 4], ['第二卷', 2, 2, 4]])
  assert.deepEqual(second.openThreads, {})
  assert.equal(second.characters.阿遥.info, '只知道箱子被取走')
  assert.equal(run('status', null, day, null, ['--chapter', '1']).entry.events[0].reader, '只知道时间')
})

test('旧稿起点不计日更，拒绝跳号、过期写入、重复文件、空稿和无依据回收', t => {
  const { state, save, chapter, run } = book(t)
  const seed = run('record', chapter(7, 0, { mode: 'seed' }))
  assert.equal(seed.next, 8)
  assert.equal(seed.volumes[0].partial, true)
  assert.equal(seed.daily.done.chapters, 0)
  const before = readFileSync(state)
  run('record', chapter(8, 0), day, /版本/)
  run('record', chapter(9, 1), day, /顺序/)
  run('record', chapter(8, 1, { file: './7.md' }), day, /同一正文/)
  run('record', chapter(8, 1, { threads: { F1: null } }), day, /未登记/)
  save('8.md', '# 第八章\n')
  run('record', chapter(8, 1), day, /正文为空/)
  run('status', null, '2026-02-29', /日期/)
  assert.deepEqual(readFileSync(state), before)
})

test('手改检测、旧章修订和后文复核不重复计数', t => {
  const { save, chapter, run } = book(t)
  run('record', chapter(1, 0))
  run('record', chapter(2, 1))
  save('1.md', '改后。')
  assert.deepEqual(run('status').drift, [1])
  run('record', chapter(3, 2), tomorrow, /先处理/)
  const revised = run('record', chapter(1, 2, { mode: 'revise' }), tomorrow)
  assert.equal(revised.reviewFrom, 2)
  assert.equal(revised.daily.done.chapters, 0)
  assert.equal(revised.volumes[0].chars, 7)
  assert.deepEqual(run('status').daily.done, { chapters: 2, chars: 7 })
  run('record', chapter(3, 3), tomorrow, /先处理/)
  run('review', { revision: 3, through: 1 }, tomorrow, /核实/)
  run('review', { revision: 3, through: 2 }, tomorrow)
  assert.equal(run('record', chapter(3, 4), tomorrow).next, 4)
})

test('两个会话同时提交时只有一份记录生效，损坏的记录不被覆盖', async t => {
  const { root, state, chapter, save, run } = book(t)
  save('输入.json', JSON.stringify(chapter(1, 0)))
  const submit = () => promisify(execFile)(process.execPath, [cli, 'record', '--book', root, '--input', join(root, '输入.json')])
  const results = await Promise.allSettled([submit(), submit()])
  assert.equal(results.filter(r => r.status === 'fulfilled').length, 1)
  assert.equal(run('status').revision, 1)
  writeFileSync(state, '{')
  run('record', chapter(2, 1), day, /JSON|property/i)
  assert.equal(readFileSync(state, 'utf8'), '{')
})
