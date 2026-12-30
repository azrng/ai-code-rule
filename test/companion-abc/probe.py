"""使用离线接口验证约定入口，所有非探针请求均拦截。"""

import json
import os
from pathlib import Path
import sys

from playwright.sync_api import expect, sync_playwright


OUTPUT = Path(__file__).resolve().parent / "artifacts/probe/check"
ORIGIN = "http://probe.test/"
STATES = {"pending": "正在加载约定…", "empty": "计划跟进或纪念日", "fail": "约定加载失败，重试"}


def verify(browser, width, mode):
    page = browser.new_page(viewport={"width": width, "height": 844}, locale="zh-CN",
                            service_workers="block")
    page.set_default_timeout(3000)
    errors = []
    page.on("pageerror", lambda error: errors.append(str(error)))

    def serve(route):
        url = route.request.url
        if url == ORIGIN:
            return route.fulfill(content_type="text/html", body=f"""
                <!doctype html><html lang="zh"><meta charset="utf-8">
                <meta name="viewport" content="width=device-width">
                <link rel="stylesheet" href="/verify.css"><div id="root"></div>
                <script>window.mode="{mode}"</script><script type="module" src="/probe.js"></script>""")
        if url in (ORIGIN + "probe.js", ORIGIN + "verify.css", ORIGIN + "auth-window.webp"):
            return route.fulfill(path=OUTPUT / url.split("/")[-1])
        errors.append(url)
        route.abort()

    page.route("**/*", serve)
    try:
        page.goto(ORIGIN)
        button = page.get_by_role("button", name="添加约定", exact=True)
        expect(button).to_be_visible()
        page.get_by_text(STATES[mode], exact=False).wait_for()
        expect(page.get_by_text("新建约定", exact=True)).to_have_count(0)
        if page.evaluate("document.documentElement.scrollWidth > innerWidth"):
            raise RuntimeError("页面横向溢出")
        if width == 390:
            button.click()
        else:
            button.focus()
            page.keyboard.press("Enter")
        dialog = page.get_by_role("dialog", name="新的约定")
        dialog.wait_for()
        page.keyboard.press("Escape")
        dialog.wait_for(state="hidden")
        if errors:
            raise RuntimeError(f"页面错误或意外请求 {errors}")
    finally:
        page.close()


def main():
    with sync_playwright() as pw:
        browser = pw.chromium.launch(headless=True, executable_path=os.getenv("COMPANION_CHROMIUM"))
        try:
            if "--browser-check" in sys.argv:
                return
            results = []
            for width in (390, 1280):
                for mode in STATES:
                    try:
                        verify(browser, width, mode)
                        results.append([width, mode, "PASS"])
                    except Exception as error:
                        results.append([width, mode, "FAIL", str(error)[:250]])
                    print(results[-1], flush=True)
            (OUTPUT / "result.json").write_text(json.dumps(results, ensure_ascii=False), encoding="utf-8")
            if any(row[2] != "PASS" for row in results):
                raise SystemExit(1)
        finally:
            browser.close()


if __name__ == "__main__":
    main()
