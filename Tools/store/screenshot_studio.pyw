"""Screenshot Studio (2026-12-09): a small Windows window for the Google Play screenshots.

Load any screenshots (any size; a two-monitor shot is cut to one monitor), pick a caption template or type
your own, see the result in the game's chosen look (style E, gradient 1), and save the finished
1920x1080 PNGs in English and Russian. «В набор магазина» also puts the frame into Design/store/screenshots
(raw/ + screenshots.tsv) and rebuilds en/ru there.

Start: Tools/store/ScreenshotStudio.bat (or `pythonw Tools/store/screenshot_studio.pyw`).
Templates: Design/store/screenshots/templates.tsv (en<TAB>ru, "Title | line under it").
Card: Design/features/store-listing.md «Screenshots».
"""
import os
import shutil
import sys
import tkinter as tk
from tkinter import filedialog, messagebox, ttk

from PIL import Image, ImageTk

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import make_screenshots as ms  # noqa: E402

SHOTS = ms.SHOTS
TEMPLATES = os.path.join(SHOTS, 'templates.tsv')
TABLE = os.path.join(SHOTS, 'screenshots.tsv')
PARTS = {'Авто': 'auto', 'Левый монитор': 'left', 'Правый монитор': 'right', 'Весь кадр': 'whole'}
CUSTOM = '— своя подпись —'
PREVIEW = (960, 540)


def read_tsv(path):
    if not os.path.exists(path):
        return [], []
    rows = [r for r in open(path, encoding='utf-8').read().splitlines() if r.strip()]
    head = rows[0].split('\t')
    return head, [dict(zip(head, r.split('\t'))) for r in rows[1:]]


class Shot:
    def __init__(self, path):
        self.path = path
        self.name = os.path.splitext(os.path.basename(path))[0]
        self.image = Image.open(path)
        self.image.load()
        self.en = ''
        self.ru = ''
        self.template = CUSTOM
        self.part = 'Авто'


class Studio(tk.Tk):
    def __init__(self):
        super().__init__()
        self.title('CityCraft — скриншоты для Google Play')
        self.geometry('1400x760')
        self.minsize(1200, 680)
        self.shots = []
        self.current = None
        self.lang = tk.StringVar(value='en')
        self.templates = []
        self._job = None
        self._photo = None
        self.load_templates()
        self.build_ui()

    # ---------- data
    def load_templates(self):
        _, rows = read_tsv(TEMPLATES)
        self.templates = [(r.get('en', ''), r.get('ru', '')) for r in rows]

    def template_names(self):
        return [CUSTOM] + [ms.split(en)[0] + '  /  ' + ms.split(ru)[0] for en, ru in self.templates]

    # ---------- layout
    def build_ui(self):
        style = ttk.Style(self)
        style.configure('TButton', padding=6)
        left = ttk.Frame(self, padding=8)
        left.pack(side='left', fill='y')
        ttk.Label(left, text='Скриншоты', font=('Segoe UI', 11, 'bold')).pack(anchor='w')
        self.listbox = tk.Listbox(left, width=34, height=24, exportselection=False, font=('Segoe UI', 10))
        self.listbox.pack(fill='y', expand=True, pady=4)
        self.listbox.bind('<<ListboxSelect>>', lambda e: self.select(self.listbox.curselection()))
        ttk.Button(left, text='Добавить скриншоты…', command=self.add).pack(fill='x', pady=2)
        ttk.Button(left, text='Убрать из списка', command=self.remove).pack(fill='x', pady=2)

        right = ttk.Frame(self, padding=8)
        right.pack(side='left', fill='both', expand=True)
        self.canvas = tk.Label(right, background='#2a1d12', width=PREVIEW[0], height=PREVIEW[1])
        self.canvas.pack(anchor='n')
        self.status = ttk.Label(right, text='Добавьте скриншоты слева.', foreground='#555')
        self.status.pack(anchor='w', pady=(4, 6))

        form = ttk.Frame(right)
        form.pack(fill='x')
        ttk.Label(form, text='Шаблон подписи').grid(row=0, column=0, sticky='w')
        self.template_box = ttk.Combobox(form, values=self.template_names(), state='readonly', width=70)
        self.template_box.grid(row=0, column=1, sticky='we', padx=6)
        self.template_box.bind('<<ComboboxSelected>>', lambda e: self.on_template())
        ttk.Label(form, text='Кадр').grid(row=0, column=2, sticky='e')
        self.part_box = ttk.Combobox(form, values=list(PARTS), state='readonly', width=16)
        self.part_box.grid(row=0, column=3, padx=6)
        self.part_box.bind('<<ComboboxSelected>>', lambda e: self.on_edit())

        ttk.Label(form, text='English').grid(row=1, column=0, sticky='w', pady=4)
        self.en_var = tk.StringVar()
        en = ttk.Entry(form, textvariable=self.en_var, width=90)
        en.grid(row=1, column=1, columnspan=3, sticky='we', padx=6)
        ttk.Label(form, text='Русский').grid(row=2, column=0, sticky='w')
        self.ru_var = tk.StringVar()
        ru = ttk.Entry(form, textvariable=self.ru_var, width=90)
        ru.grid(row=2, column=1, columnspan=3, sticky='we', padx=6)
        self.en_var.trace_add('write', lambda *a: self.on_edit())
        self.ru_var.trace_add('write', lambda *a: self.on_edit())
        ttk.Label(form, text='Формат: «Заголовок | строка под ним»', foreground='#777').grid(row=3, column=1, sticky='w', padx=6)
        form.columnconfigure(1, weight=1)

        langs = ttk.Frame(right)
        langs.pack(fill='x', pady=6)
        ttk.Label(langs, text='Предпросмотр:').pack(side='left')
        ttk.Radiobutton(langs, text='EN', value='en', variable=self.lang, command=self.refresh).pack(side='left', padx=4)
        ttk.Radiobutton(langs, text='RU', value='ru', variable=self.lang, command=self.refresh).pack(side='left', padx=4)
        ttk.Button(langs, text='Сохранить как шаблон', command=self.save_template).pack(side='left', padx=16)

        buttons = ttk.Frame(right)
        buttons.pack(fill='x', pady=4)
        ttk.Button(buttons, text='Сохранить этот (EN + RU)…', command=lambda: self.export(only_current=True)).pack(side='left', padx=2)
        ttk.Button(buttons, text='Сохранить все…', command=lambda: self.export(only_current=False)).pack(side='left', padx=2)
        ttk.Label(buttons, text='   В набор магазина под №').pack(side='left')
        self.order = tk.Spinbox(buttons, from_=1, to=8, width=3)
        self.order.pack(side='left')
        ttk.Button(buttons, text='Положить в набор', command=self.to_store_set).pack(side='left', padx=4)

    # ---------- actions
    def add(self):
        paths = filedialog.askopenfilenames(title='Скриншоты', filetypes=[('Картинки', '*.png *.jpg *.jpeg *.bmp *.webp')])
        for p in paths:
            try:
                self.shots.append(Shot(p))
                self.listbox.insert('end', os.path.basename(p))
            except Exception as e:  # a broken file should not close the window
                messagebox.showerror('Не открылось', f'{p}\n{e}')
        if self.shots and self.current is None:
            self.listbox.selection_set(0)
            self.select((0,))

    def remove(self):
        sel = self.listbox.curselection()
        if not sel:
            return
        i = sel[0]
        self.listbox.delete(i)
        del self.shots[i]
        self.current = None
        if self.shots:
            j = min(i, len(self.shots) - 1)
            self.listbox.selection_set(j)
            self.select((j,))
        else:
            self.canvas.configure(image='')

    def select(self, sel):
        if not sel:
            return
        self.current = self.shots[sel[0]]
        s = self.current
        self._loading = True
        self.template_box.set(s.template)
        self.part_box.set(s.part)
        self.en_var.set(s.en)
        self.ru_var.set(s.ru)
        self._loading = False
        self.refresh()

    def on_template(self):
        names = self.template_names()
        i = names.index(self.template_box.get())
        if i > 0:
            en, ru = self.templates[i - 1]
            self._loading = True
            self.en_var.set(en)
            self.ru_var.set(ru)
            self._loading = False
        self.on_edit()

    def on_edit(self):
        if getattr(self, '_loading', False) or self.current is None:
            return
        s = self.current
        s.en, s.ru = self.en_var.get(), self.ru_var.get()
        s.template = self.template_box.get() or CUSTOM
        s.part = self.part_box.get() or 'Авто'
        if self._job:
            self.after_cancel(self._job)
        self._job = self.after(350, self.refresh)

    def caption(self, s, lang):
        return s.en if lang == 'en' else s.ru

    def rendered(self, s, lang):
        part = PARTS.get(s.part, 'auto')
        img = s.image
        if part == 'whole':
            part = 'center'
        return ms.render(img, self.caption(s, lang) or ' ', part=part)

    def refresh(self):
        self._job = None
        s = self.current
        if s is None:
            return
        self.status.configure(text=f'{s.name}: {s.image.width}×{s.image.height} → 1920×1080   (рисую…)')
        self.update_idletasks()
        img = self.rendered(s, self.lang.get()).resize(PREVIEW, Image.LANCZOS)
        self._photo = ImageTk.PhotoImage(img)
        self.canvas.configure(image=self._photo, width=PREVIEW[0], height=PREVIEW[1])
        self.status.configure(text=f'{s.name}: {s.image.width}×{s.image.height} → 1920×1080')

    def save_template(self):
        en, ru = self.en_var.get().strip(), self.ru_var.get().strip()
        if not en or not ru:
            messagebox.showinfo('Шаблон', 'Заполните обе подписи: English и Русский.')
            return
        if not os.path.exists(TEMPLATES):
            open(TEMPLATES, 'w', encoding='utf-8').write('en\tru\n')
        with open(TEMPLATES, 'a', encoding='utf-8') as f:
            f.write(f'{en}\t{ru}\n')
        self.load_templates()
        self.template_box.configure(values=self.template_names())
        self.template_box.set(self.template_names()[-1])
        self.status.configure(text='Шаблон сохранён в templates.tsv')

    def export(self, only_current):
        items = [self.current] if only_current else self.shots
        items = [s for s in items if s is not None]
        if not items:
            return
        empty = [s.name for s in items if not s.en.strip() or not s.ru.strip()]
        if empty and not messagebox.askyesno('Без подписи', 'Нет подписи у: ' + ', '.join(empty) + '\nВсё равно сохранить?'):
            return
        folder = filedialog.askdirectory(title='Куда сохранить', initialdir=os.path.join(os.path.expanduser('~'), 'Downloads'))
        if not folder:
            return
        for k, s in enumerate(items, 1):
            for lang in ('en', 'ru'):
                self.status.configure(text=f'Сохраняю {k}/{len(items)} ({lang})…')
                self.update_idletasks()
                self.rendered(s, lang).save(os.path.join(folder, f'{s.name}_{lang}.png'), optimize=True)
        self.status.configure(text=f'Готово: {len(items) * 2} файлов в {folder}')
        os.startfile(folder)

    def to_store_set(self):
        s = self.current
        if s is None:
            return
        if not s.en.strip() or not s.ru.strip():
            messagebox.showinfo('В набор', 'Сначала заполните обе подписи.')
            return
        order = int(self.order.get())
        raw_name = f'store_{order}.png'
        os.makedirs(os.path.join(SHOTS, 'raw'), exist_ok=True)
        # the raw frame is kept already cut to one monitor and 1920x1080
        part = PARTS.get(s.part, 'auto')
        ms.to_frame(s.image, 'center' if part == 'whole' else part).save(os.path.join(SHOTS, 'raw', raw_name))
        head, rows = read_tsv(TABLE)
        head = head or ['order', 'raw', 'en', 'ru', 'note']
        rows = [r for r in rows if r.get('order') != str(order)]
        rows.append({'order': str(order), 'raw': raw_name, 'en': s.en.strip(), 'ru': s.ru.strip(), 'note': s.name})
        rows.sort(key=lambda r: int(r['order']))
        with open(TABLE, 'w', encoding='utf-8', newline='\n') as f:
            f.write('\t'.join(head) + '\n')
            for r in rows:
                f.write('\t'.join(r.get(h, '') for h in head) + '\n')
        ms.build([str(order)])
        self.status.configure(text=f'В наборе магазина под №{order}: en/{order:02d}.png и ru/{order:02d}.png')
        os.startfile(SHOTS)


if __name__ == '__main__':
    Studio().mainloop()
