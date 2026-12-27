async ({html, theme, brand, font, accent, cover}) => {
  const source = document.createElement("div")
  source.innerHTML = html
  const blocks = [...source.children]
  const title = cover && blocks[0]?.tagName === "H1" ? blocks.shift() : null
  if (title?.querySelector("img")) throw Error("请将图片放在封面标题之后")
  await Promise.all([...source.querySelectorAll("img")].map(img =>
    img.decode().catch(() => { throw Error("无法读取本地插图，请检查图片文件") })
  ))

  const cards = []
  function card(kind) {
    const sheet = document.createElement("article")
    sheet.className = theme + " " + kind
    if (font) sheet.style.setProperty("--font", '"' + font + '"')
    if (accent) sheet.style.setProperty("--accent", accent)
    sheet.innerHTML = `<header><i></i><span></span><b></b></header>
      <main></main><footer><span></span><strong></strong></footer>`
    sheet.querySelector("header span").textContent = brand
    document.body.append(sheet)
    cards.push(sheet)
    return sheet.querySelector("main")
  }

  if (title) {
    const hero = card("cover")
    hero.append(title)
    hero.insertAdjacentHTML("afterend", `<svg viewBox="0 0 1080 590" aria-hidden="true">
      <circle cx="769" cy="188" r="152" fill="var(--accent)"/>
      <path fill="var(--far)" d="M0 236 Q137 130 282 214 T615 238 Q819 110 1080 212 V590 H0Z"/>
      <path fill="var(--mid)" d="M0 136 C238 145 323 373 638 322 S862 235 1080 262 V590 H0Z"/>
      <path fill="var(--near)" d="M0 446 C293 297 454 489 754 365 Q969 274 1080 304 V590 H0Z"/>
      <g fill="none" stroke="var(--bg)" stroke-width="2.5" opacity=".55">
        <path d="M-12 505 Q128 446 324 463 T760 424 T1090 372"/>
        <path d="M-12 530 Q128 471 324 488 T760 449 T1090 397"/>
        <path d="M-12 555 Q128 496 324 513 T760 474 T1090 422"/>
      </g></svg>`)
    await document.fonts.ready
    const heading = hero.firstElementChild
    for (let size = 122; size >= 74; size -= 4) {
      heading.style.fontSize = size + "px"
      if (hero.scrollHeight <= hero.clientHeight) break
    }
  }

  const fits = node => node.scrollHeight <= node.clientHeight && node.scrollWidth <= node.clientWidth
  const isHeading = node => /^H[1-6]$/.test(node.tagName)
  let current = null
  function next() { current = card("body") }

  // 按实际行高寻找最长可容纳片段，克隆行内标记，在字素边界拆分。
  function splitText(block) {
    const walker = document.createTreeWalker(block, NodeFilter.SHOW_TEXT)
    const stops = []
    const segmenter = new Intl.Segmenter("zh", {granularity: "grapheme"})
    for (let node; (node = walker.nextNode());) {
      for (const {segment, index} of segmenter.segment(node.data)) {
        stops.push([node, index + segment.length])
      }
    }
    function part(count, rest) {
      const range = document.createRange()
      range.selectNodeContents(block)
      if (rest) range.setStart(...stops[count - 1])
      else range.setEnd(...stops[count - 1])
      const piece = block.cloneNode(false)
      piece.append(range.cloneContents())
      return piece
    }
    let low = 0, high = stops.length - 1
    while (low < high) {
      const mid = Math.ceil((low + high) / 2)
      const probe = part(mid, false)
      current.append(probe)
      if (fits(current)) low = mid
      else high = mid - 1
      probe.remove()
    }
    if (!low) throw Error("单个内容块超出画布，请缩短标题或手动分段")
    current.append(part(low, false))
    return part(low, true)
  }

  // 小标题和下一段一起量。整块可以放进新页时，不拆开段落。
  let headings = []
  function place(block) {
    if (!current) next()
    const occupied = current.childElementCount > 0
    current.append(...headings, block)
    if (!fits(current) && occupied) {
      next()
      current.append(...headings, block)
    }
    headings = []
    while (!fits(current)) {
      block.remove()
      if (!fits(current)) throw Error("小标题超出画布，请缩短：" + current.textContent.slice(0, 28))
      if (block.querySelector("img") || !/^(P|PRE|BLOCKQUOTE)$/.test(block.tagName)) {
        throw Error("单个标题、表格、列表项或图片超出画布，请拆分：" + block.textContent.slice(0, 28))
      }
      block = splitText(block)
      next()
      current.append(block)
    }
  }

  for (const block of blocks) {
    if (block.tagName === "HR") {
      if (headings.length) throw Error("分页符前只有小标题，请把标题移到下一页")
      current = null
    } else if (isHeading(block)) {
      headings.push(block)
    } else if (block.matches("ol,ul")) {
      let number = block.start
      for (const item of [...block.children]) {
        const list = block.cloneNode(false)
        if (block.tagName === "OL") list.start = number++
        list.append(item)
        place(list)
      }
    } else {
      place(block)
    }
  }
  if (headings.length) place(headings.pop())
  if (!cards.length) throw Error("没有可排版的内容")
  await document.fonts.ready
  const pad = n => String(n).padStart(2, "0")
  return cards.map((sheet, i) => {
    const hero = sheet.classList.contains("cover")

    sheet.querySelector("footer strong").textContent = pad(i + 1) + " / " + pad(cards.length)
    sheet.querySelector("footer span").style.width = (100 * (i + 1) / cards.length) + "%"
    for (const node of sheet.querySelectorAll("header, header span, main, footer")) {
      if (node.clientWidth && !fits(node)) throw Error("第 " + (i + 1) + " 页 " + node.tagName + " 溢出 " + node.scrollWidth + "x" + node.scrollHeight + " / " + node.clientWidth + "x" + node.clientHeight + "，请缩短页眉、标题或拆分内容")
    }
    return {page: i + 1, kind: hero ? "cover" : "body", markup: sheet.outerHTML}
  })
}
