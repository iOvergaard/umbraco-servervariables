import { UmbContextBase } from '@umbraco-cms/backoffice/class-api';
import { SV_VARIABLES_STORE } from './variables-store.token.js';

export class SvVariablesStore extends UmbContextBase {
  /**
   * The server variables by section, as the API returns them
   * @type {Record<string, Record<string, unknown>>}
   */
  #data = {};

  constructor(host) {
    super(host, SV_VARIABLES_STORE)
  }

  /**
   * Gets a section of server variables
   * @param {string} section The section to get
   * @returns {Record<string, unknown> | undefined}
   */
  getSection(section) {
    return this.#data[section];
  }

  /**
   * Gets all server variables
   * @returns {Record<string, Record<string, unknown>>}
   */
  getAll() {
    return this.#data;
  }

  /**
   * Sets the server variables
   * @param data
   */
  setData(data) {
    this.#data = data;
  }
}

export default SvVariablesStore;
