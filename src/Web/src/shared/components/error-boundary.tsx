import { Component, type ErrorInfo } from "react"
import { useLocation } from "react-router"
import { RotateCcw } from "lucide-react"

import { Button } from "@/shared/ui/button"
import { translate } from "@/shared/i18n"
interface State {
  error: Error | null
}

class Boundary extends Component<{ children: React.ReactNode; resetKey: string }, State> {
  state: State = { error: null }

  static getDerivedStateFromError(error: Error): State {
    return { error }
  }

  componentDidCatch(error: Error, info: ErrorInfo) {
    console.error("Page crashed", error, info.componentStack)
  }

  componentDidUpdate(previous: { resetKey: string }) {
    // Navigating away recovers from a crashed page without a full reload.
    if (previous.resetKey !== this.props.resetKey && this.state.error) {
      this.setState({ error: null })
    }
  }

  render() {
    if (!this.state.error) {
      return this.props.children
    }

    const isChunkError = /dynamically imported module|Loading chunk|Failed to fetch/i.test(this.state.error.message)

    return (
      <div role="alert" className="flex min-h-[50svh] flex-col items-center justify-center gap-4 px-4 text-center">
        <p className="font-display text-5xl font-extrabold tracking-tighter uppercase">{translate("common.thatDidntLoad")}</p>
        <p className="max-w-md text-sm leading-relaxed text-muted-foreground">
          {translate("common.somethingWentWrong")}
        </p>
        <div className="flex gap-2">
          <Button variant="outline" onClick={() => window.location.assign("/")}>
            {translate("common.backHome")}
          </Button>
          <Button onClick={() => (isChunkError ? window.location.reload() : this.setState({ error: null }))}>
            <RotateCcw /> {isChunkError ? translate("common.retry") : translate("common.tryAgain")}
          </Button>
        </div>
      </div>
    )
  }
}

/** Contains a page crash to that page; resets on navigation. */
export function RouteErrorBoundary({ children }: { children: React.ReactNode }) {
  const location = useLocation()

  return <Boundary resetKey={location.pathname}>{children}</Boundary>
}
