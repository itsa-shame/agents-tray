-- When the plugin connects by itself: in LazyVim only, once LazyVim is ready (User VeryLazy, which lazy.nvim fires after
-- the UI attached; at once when it fired already), in a Neovim with a UI and not inside another Neovim's terminal
-- ($NVIM is set: an agent's or git's editor; the outer Neovim is the helper). A headless Neovim does not, so an agent
-- never opens where nobody sees it. Without LazyVim (and Snacks) it stays off, logs why once and says so when one of
-- its commands runs. g:agents_toolkit_autostart = false turns it off.
local lazyvim = require('agents_toolkit.host.lazyvim')

local M = {}

--- What to do now: 'start', 'wait-very-lazy', 'wait-ui', or do nothing: 'off', 'nested', 'no-lazyvim'.
--- context = { autostart, nested, has_ui, supported (LazyVim and Snacks are there), very_lazy_done }.
function M.decide(context)
  if context.autostart == false or context.autostart == 0 then
    return 'off'
  end
  if context.nested then
    return 'nested'
  end
  if not context.very_lazy_done then
    return 'wait-very-lazy'
  end
  if not context.supported then
    return 'no-lazyvim'
  end
  if not context.has_ui then
    return 'wait-ui'
  end
  return 'start'
end

local last_decision = nil

--- The last decision, for :checkhealth.
function M.last_decision()
  return last_decision
end

local function current_context()
  return {
    autostart = vim.g.agents_toolkit_autostart,
    nested = (vim.env.NVIM or '') ~= '',
    has_ui = #vim.api.nvim_list_uis() > 0,
    supported = lazyvim.check(),
    very_lazy_done = lazyvim.very_lazy_done(),
  }
end

--- Runs `start()` when the rules above allow; `unsupported(reason)` when this is not LazyVim.
function M.install(start, unsupported)
  local group = vim.api.nvim_create_augroup('agents_toolkit_autostart', { clear = true })
  local function try()
    last_decision = M.decide(current_context())
    if last_decision == 'start' then
      start()
    elseif last_decision == 'wait-very-lazy' then
      vim.api.nvim_create_autocmd('User', { group = group, pattern = 'VeryLazy', once = true, callback = try })
    elseif last_decision == 'wait-ui' then
      vim.api.nvim_create_autocmd('UIEnter', { group = group, once = true, callback = try })
    elseif last_decision == 'no-lazyvim' then
      unsupported(select(2, lazyvim.check()))
    end
  end
  if vim.v.vim_did_enter == 1 then
    try()
  else
    vim.api.nvim_create_autocmd('VimEnter', { group = group, once = true, callback = try })
  end
end

return M
