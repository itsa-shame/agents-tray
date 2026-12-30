-- A lualine component with the number of agents running in this Neovim: an icon and the number, nothing when there are
-- none. The plugin adds it to the front of lualine_x of LazyVim's lualine (setup({ lualine = false }) leaves it out);
-- require('agents_toolkit').lualine() gives it for a statusline of one's own.
local M = {}

--- Nerd Font's robot (nf-md-robot, U+F06A9), as LazyVim's icons assume a Nerd Font.
M.ICON = '\243\176\154\169'

--- The component's text for `count` agents.
function M.text(count)
  return count > 0 and string.format('%s %d', M.ICON, count) or ''
end

--- A lualine component spec; `count()` gives the number of agents.
function M.component(count)
  return {
    function()
      return M.text(count())
    end,
    cond = function()
      return count() > 0
    end,
    agents_toolkit = true,
  }
end

local function has_component(section)
  for _, component in ipairs(section) do
    if type(component) == 'table' and component.agents_toolkit == true then
      return true
    end
  end
  return false
end

--- Adds the component to the front of lualine_x of the running lualine, once. False when lualine is not loaded.
function M.add(count)
  local lualine = package.loaded['lualine']
  if type(lualine) ~= 'table' or type(lualine.get_config) ~= 'function' then
    return false
  end
  local config = lualine.get_config()
  config.sections = config.sections or {}
  local section = config.sections.lualine_x or {}
  if has_component(section) then
    return true
  end
  config.sections.lualine_x = vim.list_extend({ M.component(count) }, section)
  lualine.setup(config)
  return true
end

--- Takes the component out of the running lualine again.
function M.remove()
  local lualine = package.loaded['lualine']
  if type(lualine) ~= 'table' or type(lualine.get_config) ~= 'function' then
    return
  end
  local config = lualine.get_config()
  local section = config.sections and config.sections.lualine_x or {}
  if not has_component(section) then
    return
  end
  config.sections.lualine_x = vim.tbl_filter(function(component)
    return not (type(component) == 'table' and component.agents_toolkit == true)
  end, section)
  lualine.setup(config)
end

--- Adds the component now, or when lazy.nvim loads lualine.nvim.
function M.install(count, augroup)
  if M.add(count) then
    return
  end
  vim.api.nvim_create_autocmd('User', {
    group = augroup,
    pattern = 'LazyLoad',
    desc = 'Agents Toolkit: add the agents count to lualine',
    callback = function(event)
      if event.data == 'lualine.nvim' then
        vim.schedule(function()
          M.add(count)
        end)
        return true -- once
      end
    end,
  })
end

return M
