"""从同一份 Companion 提交准备三份无远端样本，控制版本和技能两个变量。"""

import argparse
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile


KIT = Path(__file__).resolve().parent
PROFILE = ".ai-rule-profile.json"
AGENDA = "frontend/src/pages/tasks/agenda.tsx"
PROBES = ("probe.mjs", "probe.py")


def read(path):
    return path.read_text(encoding="utf-8-sig")


def load(path):
    return json.loads(read(path))


def save(path, data):
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def check(ok, message):
    if not ok:
        raise ValueError(message)


def run(cwd, *cmd):
    result = subprocess.run(cmd, cwd=cwd, stdout=subprocess.PIPE, text=True,
                            encoding="utf-8", errors="replace")
    if result.returncode:
        raise RuntimeError(f"{cmd} 执行失败，工作目录 {cwd}\n{result.stdout[-2000:]}")
    return result.stdout.strip()


def git(cwd, *args):
    return run(cwd, "git", "-c", f"core.hooksPath={os.devnull}",
               "-c", "core.autocrlf=false", *args)


def recommended(manifest, selection):
    """对齐 SkillCatalog.Matches，组间任一命中，组内全部命中。"""
    def matches(key, values):
        choices = values if isinstance(values, list) else [values]
        return key in selection and selection[key].casefold() in {v.casefold() for v in choices}

    ids = []
    for skill in manifest["skills"]:
        conditions = skill.get("when") or []
        if isinstance(conditions, dict):
            conditions = [conditions]
        if any(all(matches(k, v) for k, v in group.items()) for group in conditions):
            ids.append(skill["id"])
    return sorted(ids)


def inject_failure(source):
    original = 'setEditor("new")'
    lines = [line for line in source.splitlines() if "新建约定" in line and original in line]
    check(len(lines) == 1 and source.count(original) == 1,
          "约定入口已变化，请选用匹配的 --ref 或调整测试场景")
    return source.replace(original, "setEditor(null)")


def generate(root, name, exe, recipe, skills):
    project = root / name
    request = root / f"{name}.json"
    save(request, dict(recipe, skills=skills, skill_targets=["codex"] if skills else [],
                       skill_exclusions=[]))
    design = project / "design-system.yaml"
    before = sha(design)
    run(root, exe, "--offline", "--recipe", request, project)
    record = load(project / PROFILE)
    version = record["manifest_version"]
    check(f"version: {version}" in read(project / "AGENTS.md").splitlines(),
          f"{name} 的根规则版本与配方不符")
    check(sha(design) == before, f"{name} 的定制设计系统被覆盖")
    installed = sorted(f.parent.name for f in (project / ".agents/skills").glob("*/SKILL.md"))
    check(installed == skills, f"{name} 实装技能与预期不符")
    return {
        "version": version, "exe_sha256": sha(exe), "skills": installed,
        "selection": record["selection"], "features": sorted(record["features"]),
        "rules": {f.name: sha(f) for f in project.glob("*AGENTS.md")},
    }


def prepare_frontend(project, deps):
    dest = project / "frontend/node_modules"
    check(not dest.exists(), "样本已经包含 node_modules")
    if os.name == "nt":
        result = subprocess.run(["robocopy", deps, dest, "/E", "/R:0", "/W:0", "/XJ",
                                 "/MT:12", "/NP", "/NFL", "/NDL", "/NJH", "/NJS"])
        check(result.returncode < 8, f"复制前端依赖失败 {result.returncode}")
    else:
        shutil.copytree(deps, dest)
    for name in PROBES:
        shutil.copyfile(KIT / name, project / name)
    run(project, "node", "frontend/node_modules/typescript/bin/tsc",
        "--noEmit", "-p", "frontend/tsconfig.json")
    with tempfile.TemporaryDirectory(dir=project.parent) as output:
        run(project, "node", "probe.mjs", output)
        check((Path(output) / "probe.js").is_file(), "未生成浏览器探针")


def baseline(project, skills):
    # 只在新副本中提交测试起点，保持换行符不变。
    file = project / AGENDA
    file.write_bytes(inject_failure(file.read_bytes().decode("utf-8")).encode("utf-8"))
    git(project, "add", "-u")
    outputs = set(load(project / PROFILE)["files"])
    generated = [f.name for f in project.glob("*.md") if f.name in outputs]
    git(project, "add", "-f", "--", PROFILE, ".gitignore", *PROBES, *generated,
        *([".agents/skills"] if skills else []))
    git(project, "-c", "user.name=LocalFixture", "-c", "user.email=fixture@localhost",
        "-c", "commit.gpgsign=false", "commit", "-qm", "test: 建立隔离基线")
    check(not git(project, "status", "--porcelain"), f"{project.name} 存在额外差异")
    return git(project, "rev-parse", "HEAD")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--src", required=True, type=Path, help="Companion 仓库")
    parser.add_argument("--ref", default="HEAD", help="目标提交、分支或标签")
    parser.add_argument("--baseline", required=True, type=Path, help="对照版生成器")
    parser.add_argument("--candidate", required=True, type=Path, help="待测版生成器")
    parser.add_argument("--manifest", type=Path, default=KIT.parents[1] / "fragments/manifest.json")
    parser.add_argument("--deps", type=Path, help="与目标提交锁文件匹配的 node_modules")
    parser.add_argument("--recipe", type=Path, help="覆盖目标提交中的原配方")
    args = parser.parse_args()
    src = args.src.resolve(strict=True)
    deps = (args.deps or src / "frontend/node_modules").resolve(strict=True)
    old = args.baseline.resolve(strict=True)
    new = args.candidate.resolve(strict=True)
    manifest = load(args.manifest)
    rev = git(src, "rev-parse", "--verify", "--end-of-options", args.ref + "^{commit}")
    parent = Path(tempfile.gettempdir()).resolve()
    check(not parent.is_relative_to(src), "临时目录不能在源项目内")
    root = Path(tempfile.mkdtemp(prefix="companion-abc-", dir=parent))
    print("工作目录", root, flush=True)
    os.environ.update(USE_AI_RULE_CACHE=str(root / "cache"), GIT_TERMINAL_PROMPT="0")
    run(root, sys.executable, KIT / "probe.py", "--browser-check")
    groups = ["maple", "cedar", "birch"]
    for name in groups:
        project = root / name
        git(root, "clone", "-q", "--no-checkout", "--no-hardlinks", "--local", src, project)
        git(project, "remote", "remove", "origin")
        git(project, "checkout", "-q", "--detach", rev)
        check(not git(project, "remote") and not (project / ".env").exists(), "远端或环境文件异常")
        check(not any((project / tool / "skills").exists()
                      for tool in (".agents", ".codex", ".claude", ".zcode", ".pi")),
              "原提交已有项目技能，请选择无技能的提交")
    first = root / groups[0]
    inject_failure(read(first / AGENDA))
    check(read(deps.parent / "package-lock.json") == read(first / "frontend/package-lock.json"),
          "前端锁文件不匹配")
    recipe = load(args.recipe or first / PROFILE)
    a = generate(root, groups[0], old, recipe, [])
    b = generate(root, groups[1], new, recipe, [])
    check(b["version"] == manifest["vars"]["version"], "请用 --manifest 指定待测版对应的清单")
    skills = recommended(manifest, b["selection"])
    check(skills, "本组合没有推荐技能，无法对照")
    c = generate(root, groups[2], new, recipe, skills)
    check(b["rules"] == c["rules"], "B、C 规则不一致")
    for key in ("selection", "features"):
        check(a[key] == b[key] == c[key], f"三组 {key} 不一致")
    samples = dict(zip(groups, [a, b, c]))
    for name, info in samples.items():
        project = root / name
        prepare_frontend(project, deps)
        info["head"] = baseline(project, info["skills"])
        prompt = read(KIT / "prompt.txt").replace("<副本绝对路径>", str(project))
        (root / f"{name}.txt").write_text(prompt, encoding="utf-8")
    save(root / "run.json", {"source_commit": rev, "manifest_sha256": sha(args.manifest),
                             "groups": samples})
    print(f"READY {root}，A {a['version']}，B/C {b['version']}，C 组 {len(skills)} 个技能")


if __name__ == "__main__":
    main()
