import { expect, test } from '../../fixtures';
import { cases } from '../../helpers/cases';
import { SETUP_PASSWORD, SETUP_USER } from '../../services/remote/remote-api';
import { makeRepository } from '../../services/remote/git-repo';
import { workFolder } from '../../services/sandbox/sandbox';

/**
 * Remote agents' main path in Russian (docs/testing/windows/12-remote-agents.md REM-25): the Machines page, Add machine's
 * steps and run, a folder's review and Clean, each worded from Strings.ru.resx. Themes and scale stay a person's check.
 */
test.use({ remote: true });

const NAME = 'build box';

test.describe('Remote agents: Russian', () => {
  test('REM-25 · Машины, Add machine, the review and Clean speak Russian on the main path',
    cases('REM-25'), async ({ api, app, addMachine, card, cleanMachine, folderReview, machines, server, settings, sandbox }) => {
      test.setTimeout(300_000);
      await settings.open('Language');
      await settings.language.select.select('Ru');
      await settings.ok.click();
      await settings.waitClosed();
      // The tray menu is Russian now: the card's gear opens the settings.
      await card.open();
      await card.settings.click();
      await settings.attach();
      await settings.goTo('Machines');

      await test.step('Машины: this computer\'s row', async () => {
        await settings.crumbPage.waitFor({ text: 'Машины' });
        const [local] = await machines.rows();
        expect(local.Name).toMatch(/^Этот компьютер \(.+\)$/);
      });

      await test.step('Add machine: the title, the steps, a field\'s check, the host key, the check, the run', async () => {
        await machines.add.click();
        await addMachine.waitOpen();
        expect((await app.windowInfo('add-machine'))?.title).toBe('Добавление машины');
        expect(await addMachine.headerTexts()).toEqual(['1', 'Сервер', '2', 'Ключ хоста', '3', 'Доступ', '4', 'Проверка', '5',
          'Установка']);
        await addMachine.next.click();
        await expect.poll(() => addMachine.errorTexts()).toEqual(['Введите имя хоста или IP-адрес.']);
        await addMachine.fillServer({ address: server.address, login: SETUP_USER, password: SETUP_PASSWORD });
        await addMachine.readHostKey();
        await addMachine.trust.waitFor({ text: 'Доверять и продолжить' });
        await addMachine.trustKey();
        await addMachine.ensureKey();
        await addMachine.name.fill(NAME);
        await addMachine.check.waitFor({ text: 'Проверить сервер' });
        await addMachine.checkServer();
        await addMachine.waitForStep('Check');
        const findings = (await addMachine.findings.query())?.texts ?? [];
        expect(findings).toEqual(expect.arrayContaining(['Система:', 'Права администратора:', 'sudo с паролем']));
        await addMachine.setup.waitFor({ text: 'Установить' });
        await addMachine.setUp();
        await addMachine.done.waitFor({ state: 'visible', text: `${NAME} настроен.` });
        expect((await addMachine.run.steps())[0].Name).toBe('Подготовка');
        await addMachine.close.waitFor({ text: 'Закрыть' });
        await addMachine.close.click();
        await addMachine.waitClosed();
      });

      const machineId = (await machines.rows()).find((row) => row.Name === NAME)!.Id;
      await machines.waitForState(machineId, 'подключён', 60_000);

      await test.step('a folder\'s review: title, intro, the line-ending choice, Copy; Cancel maps nothing', async () => {
        const repo = workFolder(sandbox, 'remote-repo');
        makeRepository(repo, { 'README.md': '# remote repo\n' }, { crlf: true });
        await machines.openFolders(machineId);
        await app.picker.answer(repo);
        await machines.addFolder.click();
        expect(await folderReview.waitOpen()).toBe(`Копирование папки на ${NAME}`);
        await folderReview.intro.waitFor({ text: `${repo} ещё нет на ${NAME}. Перед первым копированием проверьте, что останется на этом компьютере.` });
        expect((await folderReview.lf.query())?.texts).toContain('Перевести репозиторий на LF (рекомендуется)');
        await folderReview.confirm.waitFor({ text: 'Скопировать' });
        await folderReview.cancel.click();
        await folderReview.waitClosed();
        expect(await api.call<unknown[]>('folders.list')).toEqual([]);
      });

      await test.step('Clean: the window, the boxes, the danger button, the result', async () => {
        await machines.show();
        await machines.clean.click();
        await cleanMachine.waitOpen();
        expect((await app.windowInfo('clean-machine'))?.title).toBe(`Очистка ${NAME}`);
        await cleanMachine.form.intro.waitFor({ contains: `Очистка останавливает сессии агентов на ${NAME}` });
        expect((await cleanMachine.form.box('sign-ins').query())?.texts).toContain('Входы агентов и подписки сервера');
        await cleanMachine.form.allNote.waitFor({ text: 'Если отмечено всё, удаляется и учётная запись агентов (agents-toolkit).' });
        await cleanMachine.form.confirm.waitFor({ text: `Очистить ${NAME}` });
        expect(await cleanMachine.form.clean()).toBe(`${NAME} очищен. Трей его забыл.`);
      });
    });
});
