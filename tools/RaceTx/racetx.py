"""The game's words in six languages: one table, SOURCES/RACETX.TXT (English | French | German | Spanish | Italian | Portuguese, a
row a line, UTF-8), built into the engine as SOURCES/RACETX_TABLE.INC (RACETX.CPP), and the checks that keep English-only text out.

    python racetx.py gen      write RACETX_TABLE.INC from RACETX.TXT
    python racetx.py check    the table's own faults, the .INC out of date, and words in the sources with no row (exit 1 on any)

A row's six columns hold the same % fields in the same order; ' | ' parts the columns; a line starting '#' is a note ('## ' an area's
name). The engine looks a line up by its English: RaceTx("...") / T("...") / Tx("...") in the code, and the menus' Label and the race's
Message take what they are given through the table themselves.
"""
import io, os, re, sys

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.normpath(os.path.join(HERE, '..', '..', 'native', 'lba2-classic-community', 'SOURCES'))
TXT = os.path.join(SRC, 'RACETX.TXT')
INC = os.path.join(SRC, 'RACETX_TABLE.INC')
LANGS = ['English', 'French', 'German', 'Spanish', 'Italian', 'Portuguese']

# The engine's font is code page 850: a letter outside it is drawn as a blank.
def in_font(s):
    try:
        s.replace('\u2019', "'").encode('cp850')
        return True
    except UnicodeEncodeError:
        return False

def fields(s):
    return re.findall(r'%(?:\.\*|[-0-9.]*)(?:ll|l|h)?[a-zA-Z]', s.replace('%%', ''))

def rows():
    out, faults, area = [], [], ''
    seen = {}
    for n, line in enumerate(io.open(TXT, encoding='utf-8').read().split('\n'), 1):
        if not line.strip(): continue
        if line.startswith('#'):
            if line.startswith('## '): area = line[3:].strip()
            continue
        cols = [c for c in line.split(' | ')]
        if len(cols) != 6:
            faults.append('RACETX.TXT:%d: %d columns, not 6' % (n, len(cols))); continue
        cols = [c.replace('\\p', '|') for c in cols]
        if cols[0] in seen:
            faults.append('RACETX.TXT:%d: the same English as line %d: %s' % (n, seen[cols[0]], cols[0])); continue
        seen[cols[0]] = n
        f0 = fields(cols[0])
        for k in range(1, 6):
            if not cols[k].strip() and cols[0].strip(): faults.append('RACETX.TXT:%d: no %s' % (n, LANGS[k]))
            if fields(cols[k]) != f0: faults.append('RACETX.TXT:%d: %s has other %% fields than the English: %s' % (n, LANGS[k], cols[k]))
            if not in_font(cols[k]): faults.append('RACETX.TXT:%d: %s has a letter the font has not: %s' % (n, LANGS[k], cols[k]))
            if cols[0][:1] == ' ' and cols[k][:1] != ' ' or cols[0][-1:] == ' ' and cols[k][-1:] != ' ':
                faults.append('RACETX.TXT:%d: %s lost the English line\'s space at an end' % (n, LANGS[k]))
        out.append((area, cols))
    return out, faults

def cstr(s):
    out = []
    for ch in s:
        if ch == '\\': out.append('\\\\')
        elif ch == '"': out.append('\\"')
        else: out.append(ch)
    return '"' + ''.join(out) + '"'

def inc_text(table):
    lines = ['// Made by tools/RaceTx/racetx.py gen from RACETX.TXT: change that file, not this one.']
    area = None
    for a, cols in table:
        if a != area:
            area = a
            lines.append('// ' + a)
        lines.append('{' + ', '.join(cstr(c) for c in cols) + '},')
    return '\n'.join(lines) + '\n'

def gen():
    table, faults = rows()
    for f in faults: print(f)
    io.open(INC, 'w', encoding='utf-8', newline='\r\n').write(inc_text(table))
    print('%d rows -> %s' % (len(table), INC))
    return 1 if faults else 0

# ---- the sources: words given to the screen ------------------------------------------------------------------------------------
# The calls whose text goes to the screen, by file: a literal given to one of them has a row (or is in ALLOW: not words).
LOOKUPS = ['RaceTx', 'RaceTxCp', 'T', 'Tx', 'TX']
SHOWN = {
    'RACEGAME.CPP': ['Label', 'Text', 'TextFitted', 'SmallText', 'SmallFitted', 'TextRoom', 'SmallWrapped', 'Wrapped', 'Page', 'PageFrame', 'AskPage', 'SayPage',
                     'TypePage', 'ScreenPage', 'GateFrame', 'PicText', 'GridPage'],
    'RACESKATE.CPP': ['SkText'],
    'RACEMOD.CPP': ['Message', 'FunSay', 'HudCentred', 'HudLeft', 'HudRight', 'StoryLine', 'HudLine', 'HudLineIn', 'HudSmall', 'HudSmallIn', 'PkCentred', 'PkSay', 'BoxSay', 'BowlSay', 'DartSay', 'BigText', 'PkWide'],
}
ALLOW_RE = re.compile(r'^[^A-Za-z]*$|^%[-0-9.]*[sd]$')

def literals(code):
    return [m.group(1) for m in re.finditer(r'"((?:[^"\\]|\\.)*)"', code)]

def call_args(text, name):
    """The text of each call of `name` in `text` (its brackets' inside), with the line it starts on."""
    out = []
    for m in re.finditer(r'(?<![A-Za-z0-9_])' + re.escape(name) + r'\s*\(', text):
        i, depth, instr = m.end(), 1, False
        while i < len(text) and depth:
            ch = text[i]
            if instr:
                if ch == '\\': i += 1
                elif ch == '"': instr = False
            elif ch == '"': instr = True
            elif ch == '(': depth += 1
            elif ch == ')': depth -= 1
            i += 1
        out.append((text.count('\n', 0, m.start()) + 1, text[m.end():i - 1]))
    return out

def strip_comments(text):
    def keep(m):
        s = m.group(0)
        return s if s.startswith('"') else re.sub(r'[^\n]', ' ', s)
    return re.sub(r'"(?:[^"\\\n]|\\.)*"|//[^\n]*|/\*.*?\*/', keep, text, flags=re.S)

def unescape(s):
    return s.replace('\\"', '"').replace('\\\\', '\\')

def source_files():
    out = []
    for root, dirs, files in os.walk(SRC):
        for f in files:
            if f.upper().endswith(('.CPP', '.H')) and not f.upper().startswith('RACETX'):
                out.append(os.path.join(root, f))
    return sorted(out)

def check():
    table, faults = rows()
    have = set(c[0] for _, c in table)
    try:
        if io.open(INC, encoding='utf-8', newline='').read().replace('\r\n', '\n') != inc_text(table):
            faults.append('RACETX_TABLE.INC is not RACETX.TXT\'s: run racetx.py gen')
    except IOError:
        faults.append('no RACETX_TABLE.INC: run racetx.py gen')
    used = set()
    for path in source_files():
        name = os.path.basename(path).upper()
        text = strip_comments(io.open(path, encoding='utf-8', errors='replace').read())
        if not any(re.search(r'(?<![A-Za-z0-9_])' + k + r'\s*\(', text) for k in LOOKUPS) and name not in SHOWN: continue
        rel = os.path.relpath(path, SRC).replace('\\', '/')
        for fn in LOOKUPS + SHOWN.get(name, []):
            for line, args in call_args(text, fn):
                if fn not in LOOKUPS and re.match(r'\s*(const\s+)?(char|S32|int|U8)\b', args): continue      # (the function's own definition)
                # (a call inside this one that looks its own words up, or only measures or names something: not this call's words)
                inner = args
                for other in LOOKUPS + ['strcmp', 'strncmp', 'strstr', 'getenv', 'Log_Info', 'sizeof']:
                    if other == fn and fn in LOOKUPS: continue
                    for _, a in call_args(inner, other): inner = inner.replace('(' + a + ')', '()')
                for lit in literals(inner):
                    s = unescape(lit)
                    if ALLOW_RE.match(s): continue
                    used.add(s)
                    if s not in have: faults.append('%s:%d: %s("%s"): no row in RACETX.TXT' % (rel, line, fn, lit))
    for f in faults: print(f)
    print('%d rows, %d of them asked for by name in the sources; %d faults' % (len(table), len(used & have), len(faults)))
    return 1 if faults else 0

if __name__ == '__main__':
    what = sys.argv[1] if len(sys.argv) > 1 else 'check'
    sys.exit(gen() if what == 'gen' else check())
