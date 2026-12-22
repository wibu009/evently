import { useEffect, useMemo, useRef, useState } from "react"
import { toast } from "sonner"
import { useMutation, useQueryClient } from "@tanstack/react-query"
import { ArrowDown, ArrowUp, ClipboardList, Eye, GripVertical, Pencil, Plus, Save, Trash2, X } from "lucide-react"

import {
  ContentSections,
  hasContent,
  newBlock,
  pageThemeStyle,
  publicItems,
  TextureOverlay,
  withBuiltInBlocks,
  type ContentBlock,
  type ContentBlockKind,
  type ContentBlockStyle,
  type ContentBlockTone,
  type ContentItem,
  type EventDetail
} from "@/shared/events"
import { useI18n, type TranslationKey } from "@/shared/i18n"
import { errorMessage } from "@/shared/lib/http"
import { useTheme } from "@/shared/theme"
import { cn } from "@/shared/lib/utils"
import { Button } from "@/shared/ui/button"
import { Input } from "@/shared/ui/input"
import { Label } from "@/shared/ui/label"
import { Textarea } from "@/shared/ui/textarea"
import { studioEventsApi } from "../../shared/api"
import {
  addableKinds,
  blockProblem,
  emptyItem,
  fieldLimits,
  isBuiltIn,
  itemFields,
  MAX_BLOCKS,
  MAX_ITEMS,
  move,
  parseItems,
  toPayload,
  type ItemField
} from "../../shared/block-editing"
import { Section } from "./sections"

const styles: ContentBlockStyle[] = ["Auto", "Cards", "List", "Showcase"]
const tones: ContentBlockTone[] = ["Plain", "Tinted", "Accent", "Inverted"]
const ruleIds = [
  "photoId",
  "qr",
  "noReentry",
  "noFood",
  "smallBags",
  "noProCameras",
  "adultsOnly",
  "childrenAccompanied",
  "lateArrival",
  "rainOrShine"
] as const

/** A block with an identity of its own, so that reordering never mixes up what is being typed. */
type EditorBlock = ContentBlock & { key: number }

function Segmented<T extends string>({ label, value, options, name, onChange }: { label: string; value: T; options: T[]; name: (v: T) => string; onChange: (v: T) => void }) {
  return (
    <fieldset>
      <legend className="mb-1.5 text-sm font-medium">{label}</legend>
      <div className="flex flex-wrap gap-1.5">
        {options.map((option) => (
          <button
            key={option}
            type="button"
            aria-pressed={value === option}
            onClick={() => onChange(option)}
            className={cn(
              "rounded-md border-2 px-3 py-1.5 text-xs font-semibold transition-colors",
              value === option ? "border-border-strong bg-foreground text-background" : "border-border hover:border-border-strong"
            )}
          >
            {name(option)}
          </button>
        ))}
      </div>
    </fieldset>
  )
}

function ItemEditor({
  id,
  kind,
  item,
  index,
  count,
  onChange,
  onMove,
  onRemove
}: {
  id: string
  kind: ContentBlockKind
  item: ContentItem
  index: number
  count: number
  onChange: (patch: Partial<ContentItem>) => void
  onMove: (to: number) => void
  onRemove: () => void
}) {
  const { t } = useI18n()
  const fields = itemFields[kind] ?? []
  const wide = (field: ItemField) => field === "detail" || kind === "Faq" || kind === "Quotes" || fields.length === 2
  return (
    <li className="rounded-md border-2 border-border p-3">
      <div className="grid gap-3 sm:grid-cols-2">
        {fields.map((field) => {
          const fieldId = `${id}-${field}`
          const props = {
            id: fieldId,
            value: item[field] ?? "",
            maxLength: fieldLimits[field],
            onChange: (e: { target: { value: string } }) => onChange({ [field]: e.target.value })
          }
          return (
            <div key={field} className={cn("space-y-1", wide(field) && "sm:col-span-2")}>
              <Label htmlFor={fieldId}>{t(`studio.blocks.fields.${kind}.${field}` as TranslationKey)}</Label>
              {field === "detail" ? <Textarea rows={2} {...props} /> : <Input {...props} placeholder={field.endsWith("Url") ? "https://…" : undefined} />}
            </div>
          )
        })}
      </div>
      <div className="mt-2 flex items-center justify-between gap-2">
        <p className="text-xs text-muted-foreground">{kind === "Faq" && item.title.trim() && !item.detail?.trim() ? t("studio.blocks.unanswered") : ""}</p>
        <div className="flex">
          <Button type="button" variant="ghost" size="icon-xs" aria-label={t("studio.blocks.itemUp", { n: index + 1 })} disabled={index === 0} onClick={() => onMove(index - 1)}>
            <ArrowUp />
          </Button>
          <Button type="button" variant="ghost" size="icon-xs" aria-label={t("studio.blocks.itemDown", { n: index + 1 })} disabled={index === count - 1} onClick={() => onMove(index + 1)}>
            <ArrowDown />
          </Button>
          <Button type="button" variant="ghost" size="icon-xs" aria-label={t("studio.blocks.removeItem", { n: index + 1 })} onClick={onRemove}>
            <Trash2 />
          </Button>
        </div>
      </div>
    </li>
  )
}

function PasteList({ kind, room, onAdd }: { kind: ContentBlockKind; room: number; onAdd: (items: ContentItem[]) => void }) {
  const { t } = useI18n()
  const [open, setOpen] = useState(false)
  const [text, setText] = useState("")
  const items = parseItems(kind, text).slice(0, room)
  const fields = (itemFields[kind] ?? []).map((f) => t(`studio.blocks.fields.${kind}.${f}` as TranslationKey)).join(" | ")

  if (!open) {
    return (
      <Button type="button" variant="ghost" size="sm" onClick={() => setOpen(true)}>
        <ClipboardList /> {t("studio.blocks.paste")}
      </Button>
    )
  }
  return (
    <div className="w-full space-y-2 rounded-md border-2 border-dashed border-border p-3">
      <Label htmlFor={`paste-${kind}`}>{t("studio.blocks.paste")}</Label>
      <p className="text-xs text-muted-foreground">{t("studio.blocks.pasteHint", { fields })}</p>
      <Textarea id={`paste-${kind}`} rows={4} value={text} onChange={(e) => setText(e.target.value)} />
      <div className="flex gap-2">
        <Button
          type="button"
          size="sm"
          variant="outline"
          disabled={items.length === 0}
          onClick={() => {
            onAdd(items)
            setText("")
            setOpen(false)
          }}
        >
          <Plus /> {t("studio.blocks.pasteAdd", { count: items.length })}
        </Button>
        <Button type="button" size="sm" variant="ghost" onClick={() => setOpen(false)}>
          {t("common.cancel")}
        </Button>
      </div>
    </div>
  )
}

function BlockForm({ id, block, onChange }: { id: string; block: ContentBlock; onChange: (patch: Partial<ContentBlock>) => void }) {
  const { t } = useI18n()
  const fields = itemFields[block.kind]
  const room = MAX_ITEMS - block.items.length
  const problem = blockProblem(block)
  const setItems = (items: ContentItem[]) => onChange({ items })
  const looks = (
    <div className="flex flex-wrap gap-x-8 gap-y-4">
      {!isBuiltIn(block.kind) && (
        <Segmented label={t("studio.blocks.style")} value={block.style} options={styles} name={(v) => t(`studio.blocks.styles.${v}`)} onChange={(style) => onChange({ style })} />
      )}
      <Segmented label={t("studio.blocks.tone")} value={block.tone} options={tones} name={(v) => t(`studio.blocks.tones.${v}`)} onChange={(tone) => onChange({ tone })} />
    </div>
  )

  if (isBuiltIn(block.kind)) {
    return (
      <div className="space-y-4">
        <p className="text-sm text-muted-foreground">{t("studio.blocks.builtInHint")}</p>
        {looks}
      </div>
    )
  }

  const rules = ruleIds.map((rule) => ({
    title: t(`studio.blocks.rules.${rule}.title`),
    detail: t(`studio.blocks.rules.${rule}.detail`) || null
  }))

  return (
    <div className="space-y-5">
      {block.kind === "Countdown" && <p className="text-sm text-muted-foreground">{t("studio.blocks.countdownHint")}</p>}
      {looks}
      <div className="grid gap-4">
        <div className="space-y-1.5">
          <Label htmlFor={`${id}-heading`}>{t("studio.blocks.heading")}</Label>
          <Input
            id={`${id}-heading`}
            maxLength={80}
            value={block.heading ?? ""}
            onChange={(e) => onChange({ heading: e.target.value })}
            placeholder={block.kind === "Text" ? undefined : t(`eventBlocks.kinds.${block.kind}` as TranslationKey)}
          />
        </div>
        <div className="space-y-1.5">
          <Label htmlFor={`${id}-body`}>{block.kind === "Text" ? t("studio.blocks.text") : t("studio.blocks.intro")}</Label>
          <Textarea id={`${id}-body`} rows={block.kind === "Text" ? 6 : 2} maxLength={4000} value={block.body ?? ""} onChange={(e) => onChange({ body: e.target.value })} />
        </div>
      </div>

      {fields && (
        <div className="space-y-3">
          {block.kind === "EntryRules" && (
            <div>
              <p className="mb-2 text-sm font-medium">{t("studio.blocks.suggestions")}</p>
              <div className="flex flex-wrap gap-1.5">
                {rules
                  .filter((rule) => !block.items.some((i) => i.title === rule.title))
                  .map((rule) => (
                    <button
                      key={rule.title}
                      type="button"
                      disabled={room <= 0}
                      onClick={() => setItems([...block.items.filter((i) => i.title.trim()), emptyItem(rule)])}
                      className="rounded-full border-2 border-border px-3 py-1 text-xs font-semibold hover:border-border-strong disabled:opacity-50"
                    >
                      + {rule.title}
                    </button>
                  ))}
              </div>
            </div>
          )}
          {block.items.length > 0 && (
            <ul className="space-y-3">
              {block.items.map((item, i) => (
                <ItemEditor
                  key={i}
                  id={`${id}-${i}`}
                  kind={block.kind}
                  item={item}
                  index={i}
                  count={block.items.length}
                  onChange={(patch) => setItems(block.items.map((other, j) => (j === i ? { ...other, ...patch } : other)))}
                  onMove={(to) => setItems(move(block.items, i, to))}
                  onRemove={() => setItems(block.items.filter((_, j) => j !== i))}
                />
              ))}
            </ul>
          )}
          <div className="flex flex-wrap items-start gap-2">
            <Button type="button" variant="outline" size="sm" disabled={room <= 0} onClick={() => setItems([...block.items, emptyItem()])}>
              <Plus /> {t("studio.blocks.addItem")}
            </Button>
            {room > 0 && <PasteList kind={block.kind} room={room} onAdd={(items) => setItems([...block.items.filter((i) => i.title.trim()), ...items])} />}
          </div>
          {room <= 0 && <p className="text-xs text-muted-foreground">{t("studio.blocks.itemLimit", { max: MAX_ITEMS })}</p>}
          {problem && <p className="text-sm font-semibold text-destructive">{t(`studio.blocks.${problem}`)}</p>}
        </div>
      )}
    </div>
  )
}

export function ContentSection({ event }: { event: EventDetail }) {
  const { t } = useI18n()
  const { resolvedTheme } = useTheme()
  const queryClient = useQueryClient()
  const nextKey = useRef(0)
  const withKeys = (blocks: ContentBlock[]): EditorBlock[] => blocks.map((b) => ({ ...b, key: nextKey.current++ }))
  const [blocks, setBlocks] = useState<EditorBlock[]>(() => withKeys(withBuiltInBlocks(event.contentBlocks)))
  const [open, setOpen] = useState<number | null>(null)
  const [dragged, setDragged] = useState<number | null>(null)
  const [preview, setPreview] = useState(false)

  // Only a change of the stored sections replaces what is being typed; saving another part of the page does not.
  const stored = useMemo(() => JSON.stringify(toPayload(withBuiltInBlocks(event.contentBlocks))), [event.contentBlocks])
  useEffect(() => setBlocks(withKeys(JSON.parse(stored) as ContentBlock[])), [stored])

  const payload = toPayload(blocks)
  const dirty = JSON.stringify(payload) !== stored
  const invalid = blocks.some((b) => blockProblem(b) !== null)

  const save = useMutation({
    mutationFn: () => studioEventsApi.updateContentBlocks(event.id, payload),
    onSuccess: () => {
      toast.success(t("studio.blocks.saved"))
      void queryClient.invalidateQueries({ queryKey: ["studio-event", event.id] })
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  const nameOf = (block: ContentBlock) => block.heading?.trim() || t(`eventBlocks.kinds.${block.kind}` as TranslationKey)
  const update = (key: number, patch: Partial<ContentBlock>) => setBlocks((all) => all.map((b) => (b.key === key ? { ...b, ...patch } : b)))
  const add = (kind: ContentBlockKind) => {
    const [created] = withKeys([newBlock(kind)])
    setBlocks((all) => {
      const venue = all.findIndex((b) => b.kind === "Venue")
      const next = [...all]
      next.splice(venue < 0 ? all.length : venue, 0, created)
      return next
    })
    setOpen(created.key)
  }
  const remove = (block: EditorBlock) => {
    if (hasContent(block) && block.kind !== "Countdown" && !window.confirm(t("studio.blocks.removeConfirm"))) return
    setBlocks((all) => all.filter((b) => b.key !== block.key))
  }

  const statusOf = (block: ContentBlock) => {
    if (!block.isVisible) return t("studio.blocks.hidden")
    if (isBuiltIn(block.kind)) return t("studio.blocks.required")
    if (!hasContent(block)) return t("studio.blocks.empty")
    return itemFields[block.kind] ? t("studio.blocks.entries", { count: publicItems(block).length }) : ""
  }

  return (
    <Section
      title={t("studio.blocks.title")}
      description={t("studio.blocks.description")}
      actions={
        <div className="flex flex-wrap items-center gap-2">
          {dirty && <span className="text-xs font-semibold text-muted-foreground">{t("studio.blocks.unsaved")}</span>}
          <Button type="button" variant="outline" onClick={() => setPreview((p) => !p)} aria-expanded={preview}>
            {preview ? <X /> : <Eye />} {preview ? t("studio.blocks.closePreview") : t("studio.blocks.preview")}
          </Button>
          <Button type="button" variant="volt" disabled={!dirty || invalid || save.isPending} onClick={() => save.mutate()}>
            <Save /> {save.isPending ? t("common.saving") : t("studio.blocks.save")}
          </Button>
        </div>
      }
    >
      <ul className="space-y-2">
        {blocks.map((block, i) => {
          const name = nameOf(block)
          const expanded = open === block.key
          return (
            <li
              key={block.key}
              // The row moves while dragging over the others, so the order on screen is the order that will be saved.
              onDragOver={(e) => {
                if (dragged === null) return
                e.preventDefault()
                setBlocks((all) => move(all, all.findIndex((b) => b.key === dragged), i))
              }}
              onDrop={(e) => {
                if (dragged !== null) e.preventDefault()
              }}
              className={cn("rounded-md border-2 border-border bg-background", dragged === block.key && "border-dashed border-border-strong opacity-60", !block.isVisible && "bg-muted/50")}
            >
              <div className="flex items-center gap-1.5 p-2">
                <span
                  draggable
                  onDragStart={(e) => {
                    e.dataTransfer.effectAllowed = "move"
                    e.dataTransfer.setData("text/plain", name)
                    setDragged(block.key)
                  }}
                  onDragEnd={() => setDragged(null)}
                  title={t("studio.blocks.drag")}
                  className="cursor-grab p-1.5 text-muted-foreground active:cursor-grabbing"
                >
                  <GripVertical aria-hidden className="size-4" />
                </span>
                <input
                  type="checkbox"
                  className="size-4 shrink-0"
                  aria-label={t("studio.blocks.show", { name })}
                  checked={block.isVisible}
                  disabled={isBuiltIn(block.kind)}
                  onChange={(e) => update(block.key, { isVisible: e.target.checked })}
                />
                <button type="button" aria-expanded={expanded} onClick={() => setOpen(expanded ? null : block.key)} className="min-w-0 flex-1 px-2 py-1 text-left">
                  <span className="block text-sm font-bold break-words">{name}</span>
                  <span className="block text-xs text-muted-foreground">{statusOf(block)}</span>
                </button>
                <Button type="button" variant="ghost" size="icon-xs" aria-label={t("studio.blocks.moveUp", { name })} disabled={i === 0} onClick={() => setBlocks((all) => move(all, i, i - 1))}>
                  <ArrowUp />
                </Button>
                <Button type="button" variant="ghost" size="icon-xs" aria-label={t("studio.blocks.moveDown", { name })} disabled={i === blocks.length - 1} onClick={() => setBlocks((all) => move(all, i, i + 1))}>
                  <ArrowDown />
                </Button>
                <Button type="button" variant="ghost" size="icon-xs" aria-label={t("studio.blocks.edit", { name })} aria-expanded={expanded} onClick={() => setOpen(expanded ? null : block.key)}>
                  {expanded ? <X /> : <Pencil />}
                </Button>
                {!isBuiltIn(block.kind) && (
                  <Button type="button" variant="ghost" size="icon-xs" aria-label={t("studio.blocks.remove", { name })} onClick={() => remove(block)}>
                    <Trash2 />
                  </Button>
                )}
              </div>
              {expanded && (
                <div className="border-t-2 border-border p-4">
                  <BlockForm id={`block-${block.key}`} block={block} onChange={(patch) => update(block.key, patch)} />
                </div>
              )}
            </li>
          )
        })}
      </ul>

      <div className="mt-5">
        <p className="mb-2 text-sm font-medium">{t("studio.blocks.add")}</p>
        {blocks.length >= MAX_BLOCKS ? (
          <p className="text-sm text-muted-foreground">{t("studio.blocks.limit", { max: MAX_BLOCKS })}</p>
        ) : (
          <div className="flex flex-wrap gap-1.5">
            {addableKinds
              .filter((kind) => kind !== "Countdown" || !blocks.some((b) => b.kind === "Countdown"))
              .map((kind) => (
                <Button key={kind} type="button" variant="outline" size="sm" onClick={() => add(kind)}>
                  <Plus /> {t(`eventBlocks.kinds.${kind}` as TranslationKey)}
                </Button>
              ))}
          </div>
        )}
      </div>

      {preview && (
        <div
          style={pageThemeStyle(event, resolvedTheme)}
          className="relative isolate mt-6 max-h-[70svh] overflow-x-hidden overflow-y-auto rounded-lg border-2 border-border-strong bg-background text-foreground [font-family:var(--font-body,var(--font-sans))]"
        >
          <TextureOverlay texture={event.texture} className="-z-10" />
          <ContentSections
            blocks={payload}
            page={event}
            about={<p className="py-6 text-center text-sm">{t("studio.blocks.previewAbout")}</p>}
            venue={<p className="py-6 text-center text-sm">{t("studio.blocks.previewVenue")}</p>}
          />
        </div>
      )}
    </Section>
  )
}
