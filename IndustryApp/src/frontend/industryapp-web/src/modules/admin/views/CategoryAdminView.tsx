import { useState } from 'react'
import {
  Alert,
  Box,
  Button,
  Chip,
  CircularProgress,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Paper,
  Stack,
  TextField,
  Typography,
} from '@mui/material'
import AddIcon from '@mui/icons-material/Add'
import { errorText } from '../../selection/model/errorText'
import { useAdminCategories, useCreateCategory, useSetCategoryActive, useUpdateCategory } from '../controller/useAdminCategories'
import { MAX_CATEGORY_LEVEL, type AdminCategoryNode } from '../model/types'

/** Açık dialog: yeni kök, yeni alt kategori veya mevcut kategorinin düzenlenmesi. */
type EditorState =
  | { kind: 'create'; parent: AdminCategoryNode | null }
  | { kind: 'edit'; node: AdminCategoryNode }

const CODE_PATTERN = /^[A-Za-z0-9_]+$/

/**
 * YA-01 · Kategori yönetimi (route /admin/categories, view #20). Hasar ağacı en fazla 3 seviyedir (Composite, PAT-02.2).
 * Pasifleştirme silme değildir: kategori rapor sihirbazından kalkar, mevcut raporlar ve usta uzmanlıkları etkilenmez.
 * Her değişiklikten sonra sunucu katalog önbelleğini temizler; sihirbaz değişikliği hemen görür.
 */
export function CategoryAdminView() {
  const tree = useAdminCategories()
  const setActive = useSetCategoryActive()
  const [editor, setEditor] = useState<EditorState | null>(null)

  return (
    <Stack spacing={3}>
      <Stack direction="row" justifyContent="space-between" alignItems="center" spacing={2}>
        <Typography variant="h5" component="h1">
          Kategoriler
        </Typography>
        <Button variant="contained" startIcon={<AddIcon />} onClick={() => setEditor({ kind: 'create', parent: null })}>
          Ana kategori ekle
        </Button>
      </Stack>

      {setActive.isError && <Alert severity="error">{errorText(setActive.error)}</Alert>}

      {tree.isPending ? (
        <Box sx={{ display: 'flex', justifyContent: 'center', py: 6 }}>
          <CircularProgress aria-label="Yükleniyor" />
        </Box>
      ) : tree.isError ? (
        <Alert severity="error">{errorText(tree.error, 'Kategoriler yüklenemedi.')}</Alert>
      ) : tree.data.length === 0 ? (
        <Alert severity="info">Henüz kategori yok.</Alert>
      ) : (
        <Paper variant="outlined" sx={{ p: 1 }}>
          {tree.data.map((node) => (
            <CategoryRow
              key={node.id}
              node={node}
              parentActive
              busy={setActive.isPending}
              onAddChild={(parent) => setEditor({ kind: 'create', parent })}
              onEdit={(target) => setEditor({ kind: 'edit', node: target })}
              onToggleActive={(target) => setActive.mutate({ id: target.id, isActive: !target.isActive })}
            />
          ))}
        </Paper>
      )}

      {editor && <CategoryEditorDialog editor={editor} onClose={() => setEditor(null)} />}
    </Stack>
  )
}

interface CategoryRowProps {
  node: AdminCategoryNode
  /** Üst kategori pasifse alt kategori sihirbazda zaten görünmez; bilgi olarak gösterilir. */
  parentActive: boolean
  busy: boolean
  onAddChild: (parent: AdminCategoryNode) => void
  onEdit: (node: AdminCategoryNode) => void
  onToggleActive: (node: AdminCategoryNode) => void
}

/** Ağacın bir düğümü ve alt düğümleri (Composite: dal ve yaprak aynı bileşenle çizilir). */
function CategoryRow({ node, parentActive, busy, onAddChild, onEdit, onToggleActive }: CategoryRowProps) {
  const canAddChild = node.level < MAX_CATEGORY_LEVEL && node.isActive

  return (
    <Box sx={{ pl: (node.level - 1) * 3 }}>
      <Stack
        direction={{ xs: 'column', sm: 'row' }}
        justifyContent="space-between"
        alignItems={{ sm: 'center' }}
        spacing={1}
        sx={{ py: 0.75, px: 1, borderRadius: 1, '&:hover': { bgcolor: 'action.hover' }, opacity: node.isActive ? 1 : 0.6 }}
      >
        <Stack direction="row" spacing={1} alignItems="center" useFlexGap flexWrap="wrap">
          <Typography variant={node.level === 1 ? 'subtitle1' : 'body2'} sx={{ fontWeight: node.level === 1 ? 600 : 400 }}>
            {node.name}
          </Typography>
          <Chip size="small" variant="outlined" label={node.code} />
          {!node.isActive && <Chip size="small" color="warning" label="Pasif" />}
          {node.isActive && !parentActive && <Chip size="small" label="Üst kategori pasif" />}
        </Stack>
        <Stack direction="row" spacing={0.5}>
          {canAddChild && (
            <Button size="small" disabled={busy} onClick={() => onAddChild(node)}>
              Alt kategori
            </Button>
          )}
          <Button size="small" disabled={busy} onClick={() => onEdit(node)}>
            Düzenle
          </Button>
          <Button size="small" color={node.isActive ? 'warning' : 'success'} disabled={busy} onClick={() => onToggleActive(node)}>
            {node.isActive ? 'Pasifleştir' : 'Aktifleştir'}
          </Button>
        </Stack>
      </Stack>
      {node.children.map((child) => (
        <CategoryRow
          key={child.id}
          node={child}
          parentActive={parentActive && node.isActive}
          busy={busy}
          onAddChild={onAddChild}
          onEdit={onEdit}
          onToggleActive={onToggleActive}
        />
      ))}
    </Box>
  )
}

/** Yeni kategori veya ad/sıra düzenleme. Kod yalnızca oluştururken girilir; raporlar koda değil kimliğe bağlıdır. */
function CategoryEditorDialog({ editor, onClose }: { editor: EditorState; onClose: () => void }) {
  const create = useCreateCategory()
  const update = useUpdateCategory()
  const isCreate = editor.kind === 'create'
  const [code, setCode] = useState('')
  const [name, setName] = useState(editor.kind === 'edit' ? editor.node.name : '')
  const [sortOrder, setSortOrder] = useState(editor.kind === 'edit' ? editor.node.sortOrder : 0)
  const [touched, setTouched] = useState(false)

  const busy = create.isPending || update.isPending
  const error = create.error ?? update.error
  const codeError = isCreate && (code.trim().length === 0 || code.length > 50 || !CODE_PATTERN.test(code.trim()))
  const nameError = name.trim().length === 0 || name.length > 100
  const sortError = !Number.isInteger(sortOrder) || sortOrder < 0

  const title =
    editor.kind === 'edit'
      ? `"${editor.node.name}" kategorisini düzenle`
      : editor.parent
        ? `"${editor.parent.name}" altına kategori ekle`
        : 'Ana kategori ekle'

  const save = () => {
    setTouched(true)
    if (codeError || nameError || sortError) return
    if (editor.kind === 'create') {
      create.mutate(
        { parentId: editor.parent?.id ?? null, code: code.trim().toUpperCase(), name: name.trim(), sortOrder },
        { onSuccess: onClose },
      )
    } else {
      update.mutate({ id: editor.node.id, request: { name: name.trim(), sortOrder } }, { onSuccess: onClose })
    }
  }

  return (
    <Dialog open onClose={busy ? undefined : onClose} maxWidth="xs" fullWidth>
      <DialogTitle>{title}</DialogTitle>
      <DialogContent>
        <Stack spacing={2} sx={{ pt: 1 }}>
          {error && <Alert severity="error">{errorText(error)}</Alert>}
          {isCreate && (
            <TextField
              label="Kod"
              value={code}
              onChange={(event) => setCode(event.target.value.toUpperCase())}
              error={touched && codeError}
              helperText={touched && codeError ? 'Kod zorunludur; yalnızca harf, rakam ve alt çizgi (en fazla 50).' : 'ör. BODY_ROOF'}
              autoFocus
            />
          )}
          <TextField
            label="Ad"
            value={name}
            onChange={(event) => setName(event.target.value)}
            error={touched && nameError}
            helperText={touched && nameError ? 'Ad zorunludur (en fazla 100 karakter).' : undefined}
            autoFocus={!isCreate}
          />
          <TextField
            label="Sıra"
            type="number"
            inputProps={{ min: 0, step: 1 }}
            value={Number.isNaN(sortOrder) ? '' : sortOrder}
            onChange={(event) => setSortOrder(event.target.value === '' ? Number.NaN : Number(event.target.value))}
            error={touched && sortError}
            helperText={touched && sortError ? 'Sıra 0 veya daha büyük bir tam sayı olmalıdır.' : 'Küçük sayı önce gösterilir.'}
          />
        </Stack>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose} disabled={busy}>
          Vazgeç
        </Button>
        <Button variant="contained" onClick={save} disabled={busy}>
          Kaydet
        </Button>
      </DialogActions>
    </Dialog>
  )
}
