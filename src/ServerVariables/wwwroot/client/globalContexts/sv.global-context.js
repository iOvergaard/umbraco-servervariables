import { UmbContextBase } from '@umbraco-cms/backoffice/class-api';
import SvRepository from '../repositories/sv.repository.js';

export class SvGlobalContext extends UmbContextBase {
  #repository = new SvRepository(this._host);

  constructor(host) {
    super(host, 'ServerVariablesContext');
  }

  /**
   * Gets all server variables, by section
   * @returns {Promise<Record<string, Record<string, unknown>>>}
   */
  getAll() {
    return this.#repository.requestAll();
  }

  /**
   * Gets a section of server variables
   * @param section The section, e.g. 'index'
   * @returns {Promise<Record<string, unknown> | undefined>}
   */
  getSection(section) {
    return this.#repository.requestSection(section);
  }
}

export default SvGlobalContext;
