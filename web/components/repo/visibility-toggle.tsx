"use client";

import * as React from "react";
import { Switch } from "@/components/ui/switch";
import { Spinner } from "@/components/ui/spinner";
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover";
import { Globe, Lock, Info } from "lucide-react";
import { cn } from "@/lib/utils";
import { updateRepositoryVisibility } from "@/lib/repository-api";
import { toast } from "sonner";
import { useTranslations } from "@/hooks/use-translations";

export interface VisibilityToggleProps {
  repositoryId: string;
  isPublic: boolean;
  hasPassword: boolean;
  onVisibilityChange: (newIsPublic: boolean) => void;
  disabled?: boolean;
}

export function VisibilityToggle({
  repositoryId,
  isPublic,
  hasPassword,
  onVisibilityChange,
  disabled = false,
}: VisibilityToggleProps) {
  const t = useTranslations();
  const [isLoading, setIsLoading] = React.useState(false);
  const [currentIsPublic, setCurrentIsPublic] = React.useState(isPublic);

  // Synchronize external state changes
  React.useEffect(() => {
    setCurrentIsPublic(isPublic);
  }, [isPublic]);

  // Determine if switching to private is possible
  // Only when the repository has a password，can be set to private
  const canSetPrivate = hasPassword;

  // Determine if switch should be disabled
  // 1. Externally passed in disabled
  // 2. Loading
  // 3. Currently public and has no password（Cannot switch to private）
  const isDisabled = disabled || isLoading || (currentIsPublic && !canSetPrivate);

  const handleToggle = async (checked: boolean) => {
    // checked = true Represents public，checked = false Represents private
    const newIsPublic = checked;

    // If attempting to set to private without a password，Block operation
    if (!newIsPublic && !canSetPrivate) {
      toast.error(t("home.private.visibility.noPasswordError"));
      return;
    }

    setIsLoading(true);

    try {
      const response = await updateRepositoryVisibility({
        repositoryId,
        isPublic: newIsPublic,
      });

      if (response.success) {
        setCurrentIsPublic(response.isPublic);
        onVisibilityChange(response.isPublic);
        toast.success(
          response.isPublic
            ? t("home.private.visibility.setPublicSuccess")
            : t("home.private.visibility.setPrivateSuccess")
        );
      } else {
        toast.error(response.errorMessage || t("home.private.visibility.updateError"));
      }
    } catch (error) {
      console.error("Failed to update visibility:", error);
      toast.error(t("home.private.visibility.updateError"));
    } finally {
      setIsLoading(false);
    }
  };

  // Render toggle content
  const renderSwitch = () => (
    <div className="flex items-center gap-2">
      {isLoading ? (
        <Spinner className="h-4 w-4" />
      ) : currentIsPublic ? (
        <Globe className="h-4 w-4 text-muted-foreground" />
      ) : (
        <Lock className="h-4 w-4 text-muted-foreground" />
      )}
      <Switch
        checked={currentIsPublic}
        onCheckedChange={handleToggle}
        disabled={isDisabled}
        aria-label={currentIsPublic ? t("home.private.visibility.public") : t("home.private.visibility.private")}
      />
      <span className="text-sm text-muted-foreground">
        {currentIsPublic ? t("home.private.visibility.public") : t("home.private.visibility.private")}
      </span>
    </div>
  );

  // If unable to set to private（No password），Show switch with hint
  if (currentIsPublic && !canSetPrivate) {
    return (
      <Popover>
        <PopoverTrigger asChild>
          <div
            className={cn(
              "flex items-center gap-1 cursor-help",
              isDisabled && "opacity-50"
            )}
          >
            {renderSwitch()}
            <Info className="h-3.5 w-3.5 text-muted-foreground" />
          </div>
        </PopoverTrigger>
        <PopoverContent className="w-64 p-3" side="top">
          <p className="text-sm text-muted-foreground">
            {t("home.private.visibility.noPasswordTooltip")}
          </p>
        </PopoverContent>
      </Popover>
    );
  }

  return (
    <div
      className={cn(
        "flex items-center",
        isDisabled && "opacity-50"
      )}
    >
      {renderSwitch()}
    </div>
  );
}
