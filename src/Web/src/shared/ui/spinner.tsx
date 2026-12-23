import { Loader2Icon } from "lucide-react"

import { translate } from "@/shared/i18n"
import { cn } from "@/shared/lib/utils"
function Spinner({ className, ...props }: React.ComponentProps<typeof Loader2Icon>) {
  return (
    <Loader2Icon
      role="status"
      aria-label={translate("common.loading")}
      className={cn("size-4 animate-spin text-muted-foreground", className)}
      {...props}
    />
  )
}

export { Spinner }
