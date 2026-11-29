import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, inject, OnInit, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { BadgeModule } from 'primeng/badge';
import { ButtonModule } from 'primeng/button';
import { Drawer, DrawerModule } from 'primeng/drawer';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { PaginatorModule, PaginatorState } from 'primeng/paginator';
import { SkeletonModule } from 'primeng/skeleton';
import { TableModule } from 'primeng/table';
import { TabsModule } from 'primeng/tabs';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { debounceTime, Subject } from 'rxjs';
import { ConfirmService } from '../../core/confirm/confirm.service';
import { SoundService } from '../../core/sound/sound.service';
import { Task, TaskStatus } from '../../core/tasks/task.models';
import { ALL_STATUSES_TAB, StatusTab, TaskFocus, TasksStore } from '../../core/tasks/tasks.store';
import { ColorModeToggleComponent } from '../../shared/color-mode-toggle.component';
import { LanguageSwitcherComponent } from '../../shared/language-switcher.component';
import { AppDatePipe } from '../../shared/pipes/app-date.pipe';
import { releaseDrawerBackdrop } from '../../shared/release-drawer-backdrop';
import { SoundSettingsMenuComponent } from '../../shared/sound-settings-menu.component';
import { UserMenuComponent } from '../../shared/user-menu.component';
import { TaskFormComponent } from './task-form.component';

type EditorState = { mode: 'create' } | { mode: 'edit'; task: Task } | { mode: 'duplicate'; task: Task } | null;
type EditorMode  = NonNullable<EditorState>['mode'];

const EDITOR_TITLE_KEY: Record<EditorMode, string> = {
  create:    'tasks.newTask',
  edit:      'tasks.editTask',
  duplicate: 'tasks.duplicateTask',
};

type OpenStatusFocus      = Extract<TaskFocus, 'Todo' | 'InProgress'>;
type ClosedOrOverdueFocus = Extract<TaskFocus, 'Done' | 'Overdue'>;

interface OpenStatusTile {
  focus:     OpenStatusFocus;
  countKey:  'todo' | 'inProgress';
  labelKey:  string;
  hintKey:   string;
  iconClass: string;
  tone:      'slate' | 'amber';
}

const OPEN_STATUS_TILES: readonly OpenStatusTile[] = [
  { focus: 'Todo', countKey: 'todo', labelKey: 'stats.todo', hintKey: 'stats.todoHint', iconClass: 'pi pi-circle', tone: 'slate' },
  {
    focus:     'InProgress',
    countKey:  'inProgress',
    labelKey:  'stats.inProgress',
    hintKey:   'stats.inProgressHint',
    iconClass: 'pi pi-bolt',
    tone:      'amber',
  },
];

const FOCUS_LABEL_KEY: Record<TaskFocus, string> = {
  Open:       'stats.open',
  Todo:       'stats.todo',
  InProgress: 'stats.inProgress',
  Done:       'stats.closed',
  Overdue:    'stats.overdue',
};

interface TransitionButtonStyle {
  labelKey:  string;
  iconClass: string;
  severity:  'primary' | 'success' | 'secondary';
}

const TRANSITION_BUTTON_STYLE_BY_CURRENT_STATUS: Record<TaskStatus, TransitionButtonStyle> = {
  Todo:       { labelKey: 'actions.start', iconClass: 'pi pi-play', severity: 'primary' },
  InProgress: { labelKey: 'actions.markDone', iconClass: 'pi pi-check', severity: 'success' },
  Done:       { labelKey: 'actions.reopen', iconClass: 'pi pi-replay', severity: 'secondary' },
};

const STATUS_TAG_SEVERITY: Record<string, 'secondary' | 'info' | 'success'> = {
  Todo:       'secondary',
  InProgress: 'info',
  Done:       'success',
};

const PAUSE_IN_TYPING_BEFORE_SEARCHING_MS = 300;

const TABLE_SCROLL_HEIGHT_LEAVING_ROOM_FOR_CARDS_TABS_AND_PAGINATOR = 'max(300px, calc(100dvh - 500px))';

@Component({
  selector: 'app-tasks-page',
  imports: [
    AppDatePipe,
    NgTemplateOutlet,
    TooltipModule,
    TranslatePipe,
    TaskFormComponent,
    LanguageSwitcherComponent,
    ColorModeToggleComponent,
    SoundSettingsMenuComponent,
    UserMenuComponent,
    BadgeModule,
    ButtonModule,
    DrawerModule,
    IconFieldModule,
    InputIconModule,
    InputTextModule,
    MessageModule,
    PaginatorModule,
    SkeletonModule,
    TableModule,
    TagModule,
    TabsModule,
  ],
  templateUrl: './tasks-page.component.html',
  styleUrl:    './tasks-page.component.scss',
})
export class TasksPageComponent implements OnInit {
  readonly store                   = inject(TasksStore);
  private readonly confirm         = inject(ConfirmService);
  private readonly sound           = inject(SoundService);
  private readonly translate       = inject(TranslateService);
  private readonly editorDrawer    = viewChild<Drawer>('editorDrawer');
  private readonly typedSearchText = new Subject<string>();

  readonly allStatusesTab    = ALL_STATUSES_TAB;
  readonly statusTabs        = computed<StatusTab[]>(() => [ALL_STATUSES_TAB, ...this.store.statuses()]);
  readonly statusTagSeverity = STATUS_TAG_SEVERITY;
  readonly openStatusTiles   = OPEN_STATUS_TILES;
  readonly tableScrollHeight = TABLE_SCROLL_HEIGHT_LEAVING_ROOM_FOR_CARDS_TABS_AND_PAGINATOR;

  readonly searchBoxText  = signal('');
  readonly editor         = signal<EditorState>(null);
  readonly editorTitleKey = computed(() => EDITOR_TITLE_KEY[this.editor()?.mode ?? 'create']);

  readonly isFirstLoad = computed(() => !this.store.hasLoaded() && !this.store.error());

  readonly summaryCards = computed(() => {
    const counts = this.store.counts();
    return {
      open:       counts.Todo + counts.InProgress,
      todo:       counts.Todo,
      inProgress: counts.InProgress,
      done:       counts.Done,
      overdue:    counts.overdue,
      donePercent: counts.All === 0 ? 0 : Math.round((counts.Done / counts.All) * 100),
    };
  });

  readonly focusLabelKey = computed(() => {
    const focus = this.store.focus();
    return focus === null ? null : FOCUS_LABEL_KEY[focus];
  });

  constructor() {
    this.typedSearchText
      .pipe(debounceTime(PAUSE_IN_TYPING_BEFORE_SEARCHING_MS), takeUntilDestroyed())
      .subscribe((typedText) => void this.store.search(typedText));
  }

  ngOnInit(): void {
    this.store.reset();
    void this.store.load();
  }

  onSearchTyped(typedText: string): void {
    this.searchBoxText.set(typedText);
    this.typedSearchText.next(typedText);
  }

  clearSearch(): void {
    this.onSearchTyped('');
    void this.store.search('');
  }

  transitionButtonStyle(currentStatus: TaskStatus): TransitionButtonStyle {
    return TRANSITION_BUTTON_STYLE_BY_CURRENT_STATUS[currentStatus];
  }

  isOpenGroupDimmed(): boolean {
    const focus = this.store.focus();
    return focus === 'Done' || focus === 'Overdue';
  }

  isOpenStatusTileDimmed(tileFocus: OpenStatusFocus): boolean {
    const focus                  = this.store.focus();
    const wholeOpenGroupSelected = focus === 'Open';
    return focus !== null && focus !== tileFocus && !wholeOpenGroupSelected;
  }

  isSummaryCardDimmed(cardFocus: ClosedOrOverdueFocus): boolean {
    const focus = this.store.focus();
    return focus !== null && focus !== cardFocus;
  }

  onPageChange(paginatorState: PaginatorState): void {
    const zeroBasedPageIndex = paginatorState.page ?? 0;
    void this.store.goToPage(zeroBasedPageIndex + 1, paginatorState.rows);
  }

  openCreateEditor(): void {
    this.editor.set({ mode: 'create' });
  }

  openEditEditor(task: Task): void {
    this.editor.set({ mode: 'edit', task });
  }

  openDuplicateEditor(task: Task): void {
    this.editor.set({ mode: 'duplicate', task });
  }

  closeEditor(): void {
    releaseDrawerBackdrop(this.editorDrawer());
    this.editor.set(null);
  }

  cancelEditor(): void {
    if (this.editor() === null) return;
    this.sound.play('dismiss');
    this.closeEditor();
  }

  async confirmDelete(task: Task): Promise<void> {
    const translateNow = (key: string, params?: object) => this.translate.instant(key, params) as string;
    const accepted = await this.confirm.ask({
      header:         translateNow('tasks.deleteTask'),
      message:        translateNow('tasks.deleteConfirmMessage', { title: task.title }),
      acceptLabel:    translateNow('tasks.deleteConfirmAccept'),
      rejectLabel:    translateNow('common.cancel'),
      acceptSeverity: 'danger',
    });
    if (accepted) await this.store.remove(task.id);
  }
}
