import { useState } from "react"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { Archive, Check, Pencil, Plus } from "lucide-react"

import { ErrorState, LoadingState, PageHeader } from "@/shared/components/states"
import { useI18n } from "@/shared/i18n"
import { Button } from "@/shared/ui/button"
import { Input } from "@/shared/ui/input"
import { errorMessage } from "@/shared/lib/http"
import { consoleApi } from "../../api"

/** Platform-wide taxonomy that organizers file their events under. */
export function CategoriesPage() {
  const { t } = useI18n()
  const queryClient = useQueryClient()
  const [name, setName] = useState("")
  const [editing, setEditing] = useState<{ id: string; name: string } | null>(null)
  const categories = useQuery({ queryKey: ["categories"], queryFn: ({ signal }) => consoleApi.categories(signal) })
  const refresh = () => void queryClient.invalidateQueries({ queryKey: ["categories"] })
  const onError = (error: unknown) => toast.error(errorMessage(error))

  const create = useMutation({ mutationFn: () => consoleApi.createCategory(name.trim()), onSuccess: () => (setName(""), refresh()), onError })
  const rename = useMutation({ mutationFn: (c: { id: string; name: string }) => consoleApi.renameCategory(c.id, c.name.trim()), onSuccess: () => (setEditing(null), refresh()), onError })
  const archive = useMutation({ mutationFn: (id: string) => consoleApi.archiveCategory(id), onSuccess: refresh, onError })

  return (
    <div className="max-w-3xl">
      <PageHeader eyebrow={t("console.categories.eyebrow")} title={t("console.categoriesTitle")} description={t("console.categories.description")} />
      <form
        className="mb-6 flex gap-2"
        onSubmit={(e) => {
          e.preventDefault()
          if (name.trim()) create.mutate()
        }}
      >
        <Input aria-label={t("console.categories.new")} value={name} maxLength={100} onChange={(e) => setName(e.target.value)} placeholder={t("console.categories.example")} />
        <Button type="submit" disabled={!name.trim() || create.isPending}>
          <Plus /> {t("common.add")}
        </Button>
      </form>
      {categories.isPending ? (
        <LoadingState />
      ) : categories.isError ? (
        <ErrorState error={categories.error} onRetry={() => void categories.refetch()} />
      ) : (
        <ul className="divide-y-2 divide-border overflow-hidden rounded-lg border-2 border-border-strong bg-card">
          {categories.data.map((c) => (
            <li key={c.id} className="flex items-center gap-3 px-4 py-3">
              {editing?.id === c.id ? (
                <>
                  <Input aria-label={t("console.categories.name")} value={editing.name} onChange={(e) => setEditing({ id: c.id, name: e.target.value })} />
                  <Button size="icon-sm" aria-label={t("common.save")} onClick={() => rename.mutate(editing)}>
                    <Check />
                  </Button>
                </>
              ) : (
                <>
                  <span className={c.isArchived ? "flex-1 text-muted-foreground line-through" : "flex-1 font-semibold"}>{c.name}</span>
                  {!c.isArchived && (
                    <>
                      <Button variant="ghost" size="icon-sm" aria-label={t("console.categories.rename", { name: c.name })} onClick={() => setEditing({ id: c.id, name: c.name })}>
                        <Pencil />
                      </Button>
                      <Button variant="ghost" size="icon-sm" aria-label={t("console.categories.archive", { name: c.name })} onClick={() => archive.mutate(c.id)}>
                        <Archive />
                      </Button>
                    </>
                  )}
                </>
              )}
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}
